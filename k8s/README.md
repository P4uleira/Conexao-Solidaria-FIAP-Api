# Conexão Solidária no Kubernetes

Sobe API, Worker, RabbitMQ, PostgreSQL, MongoDB, Prometheus e Grafana em um cluster local. O Zabbix é opcional, no fim.

## Antes de começar

- [Docker](https://docs.docker.com/get-docker/), [kubectl](https://kubernetes.io/docs/tasks/tools/) e [Kind](https://kind.sigs.k8s.io/docs/user/quick-start/#installation)
- Cerca de 4 GB de memória livres para o Docker
- Internet na primeira vez, para baixar as imagens
- Para o script de demonstração: `curl` e `jq` (no Windows, use Git Bash ou WSL)

Clone os dois repositórios lado a lado, com estes nomes de pasta:

```bash
git clone https://github.com/P4uleira/Conexao-Solidaria-FIAP-Api.git
git clone https://github.com/P4uleira/Conexao-Solidaria-FIAP-Worker.git
cd Conexao-Solidaria-FIAP-Api
```

Rode todos os comandos na raiz do repositório da API.

## Subir do zero

1. Crie o cluster:

   ```bash
   kind create cluster --config k8s/kind-config.yaml
   ```

2. Gere as imagens da API, do site e do Worker:

   ```bash
   docker build -f src/ConexaoSolidaria.Api/Dockerfile -t conexao-solidaria-api:local .
   docker build -f src/ConexaoSolidaria.Web/Dockerfile -t conexao-solidaria-web:local .
   docker build -f ../Conexao-Solidaria-FIAP-Worker/src/ConexaoSolidaria.Worker/Dockerfile -t conexao-solidaria-worker:local ../Conexao-Solidaria-FIAP-Worker
   ```

3. Envie as imagens para o cluster:

   ```bash
   kind load docker-image conexao-solidaria-api:local conexao-solidaria-web:local conexao-solidaria-worker:local --name conexao-solidaria
   ```

4. Crie o arquivo de senhas. Ele não vai para o Git. Os valores de exemplo já funcionam; se quiser, troque-os agora:

   ```bash
   cp k8s/secret.env.example k8s/secret.env
   ```

5. Suba tudo e espere ficar pronto:

   ```bash
   kubectl apply -k k8s
   kubectl -n conexao-solidaria wait --for=condition=Available deployment --all --timeout=10m
   ```

6. Confira os pods. Todos devem estar `Running`, menos o `mongodb-iniciar`, que termina como `Completed`:

   ```bash
   kubectl -n conexao-solidaria get pods
   ```

Use `kubectl apply -k`, não `-f`: a pasta usa Kustomize, que já vem no kubectl.

## Endereços

| O quê | Endereço | Acesso (valores de exemplo) |
|---|---|---|
| Site | http://localhost:30081 | gestor, abaixo |
| Swagger da API | http://localhost:30080/swagger | gestor: `gestor@esperancasolidaria.org` / `Troque-Esta-Senha-1` |
| Grafana | http://localhost:30300 | `admin` / `troque-esta-senha-grafana` |
| RabbitMQ | http://localhost:31672 | `conexao` / `troque-esta-senha-mq` |
| Prometheus | http://localhost:30090 | sem login |

## Ver funcionando

Percorra login, campanha, doação, fila, Worker e consulta pública:

```bash
GESTOR_SENHA='Troque-Esta-Senha-1' bash scripts/demo.sh http://localhost:30080
```

Abra o Grafana: o dashboard **Conexão Solidária** é a página inicial. Para os gráficos terem movimento, repita o fluxo:

```bash
for i in $(seq 30); do GESTOR_SENHA='Troque-Esta-Senha-1' bash scripts/demo.sh http://localhost:30080; sleep 1; done
```

![Dashboard do Grafana](dashboard.png)

### Mostrar a mensagem na fila (vídeo)

O Worker consome em milissegundos. Para ver a mensagem parada:

1. Desligue o Worker: `kubectl -n conexao-solidaria scale deployment/worker --replicas=0`
2. Envie uma doação pelo Swagger. Em até 10 segundos, a fila `doacoes.processamento` cresce no RabbitMQ e no Grafana, e o total público não muda.
3. Religue: `kubectl -n conexao-solidaria scale deployment/worker --replicas=1`. A fila esvazia e o total é atualizado.

## O que há no dashboard

| Painel | De onde vem |
|---|---|
| API, Worker e RabbitMQ no ar | `up` do Prometheus |
| Doações recebidas, processadas e falhas | contadores da API e do Worker em `/metrics` |
| Requisições HTTP por status e tempo de resposta | `/metrics` da API |
| Mensagens nas filas | plugin Prometheus do RabbitMQ |
| CPU e memória, por serviço e por pod | cAdvisor, embutido no kubelet |

Os contadores recomeçam do zero quando um pod reinicia. O total que vale é o da API pública.

## Arquivos

| Pasta ou arquivo | Conteúdo |
|---|---|
| `kind-config.yaml` | Cluster e portas publicadas no `localhost` |
| `kustomization.yaml` | Lista do que é aplicado, nomes das imagens e origem do Secret |
| `app/` | ConfigMap, API (2 réplicas), Worker, site, PostgreSQL, MongoDB e RabbitMQ |
| `observabilidade/` | Prometheus, Grafana e o dashboard em JSON |
| `zabbix/` | Zabbix, opcional |

- Os pods podem subir em qualquer ordem. `/health/live` diz se o processo está de pé; `/health/ready` só fica verde quando bancos e fila respondem.
- O Job `mongodb-iniciar` cria o replica set `rs0`, exigido pelas transações do Worker, e dois usuários: `worker` grava em `doacoes_db`; `api` só lê.

## Zabbix (opcional)

O enunciado cita o Zabbix no título de um requisito, sem dizer o que ele deve fazer. **Suposição:** ele consulta `/health/ready` da API e do Worker a cada 30 segundos e abre um alerta quando um deles sai do ar.

```bash
kubectl apply -k k8s/zabbix
kubectl -n conexao-solidaria wait --for=condition=Complete job/zabbix-configurar --timeout=10m
```

Abra http://localhost:30880 com `Admin` / `Troque-Esta-Senha-Zbx-1`. Desligue o Worker como acima e, em até um minuto, "Worker fora do ar" aparece em **Monitoring > Problems**.

Parado, usa cerca de 300 MB; ao criar as próprias tabelas, passa de 900 MB por alguns segundos. Os dados não são persistidos. Se o pod `zabbix-db` for recriado, rode os dois comandos abaixo e suba de novo. Para retirar sem afetar o resto:

```bash
kubectl delete -k k8s/zabbix
```

## Depois de mudar algo

- **Código:** refaça os passos 2 e 3 e rode `kubectl -n conexao-solidaria rollout restart deployment/api deployment/worker deployment/web`.
- **ConfigMap da aplicação ou do Prometheus:** `kubectl apply -k k8s` e depois `rollout restart` do deployment afetado.
- **Senhas dos bancos ou do RabbitMQ:** elas só valem na primeira subida, porque ficam gravadas nos volumes. Apague o cluster e suba de novo.

### Cluster criado antes do site

As portas do Kind são definidas na criação. Se o seu cluster é anterior ao site, faça os passos 2, 3 e 5 e abra o acesso com o comando abaixo, que precisa ficar rodando. O site responde em http://localhost:30081.

```bash
kubectl -n conexao-solidaria port-forward service/web 30081:8080
```

## Apagar tudo

Remove o cluster e todos os dados:

```bash
kind delete cluster --name conexao-solidaria
```

## Se algo der errado

| Sintoma | O que fazer |
|---|---|
| `ErrImagePull` em `api`, `web` ou `worker` | Faltou o passo 3 |
| `secret.env: no such file` | Faltou o passo 4 |
| Pod parado em `Pending` | Falta memória ou CPU: `kubectl -n conexao-solidaria describe pod <nome>` |
| Porta em uso ao criar o cluster | Troque o `hostPort` em `kind-config.yaml` |
| API ou Worker sem ficar `Ready` | `kubectl -n conexao-solidaria logs deployment/api` (ou `worker`) |

## Outros clusters (não testado)

**Minikube:** troque o passo 1 por `minikube start --memory=4g` e o passo 3 por `minikube image load <imagem>`, uma vez por imagem. Para acessar, use `kubectl -n conexao-solidaria port-forward service/<nome> <porta local>:<porta>`: `api` 30080:8080, `web` 30081:8080, `grafana` 30300:3000, `rabbitmq-ui` 31672:15672, `prometheus` 30090:9090.

## O que foi testado

Em cluster Kind novo (Kubernetes 1.37, Linux), com os dois repositórios clonados lado a lado: passos 1 a 6, fluxo de doação completo, todos os endereços da tabela, dashboard com dados reais, fila com o Worker desligado e alerta do Zabbix.

O site entrou depois: o fluxo completo foi testado com `docker compose`, e no Kind só a subida do pod e o endereço.

Não foi testado: Windows, macOS, Minikube, Docker Desktop, imagens publicadas pelo CI e o download das imagens públicas pelo próprio cluster (no teste, elas foram baixadas antes e carregadas nele).
