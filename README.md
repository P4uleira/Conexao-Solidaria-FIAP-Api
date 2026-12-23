# Conexão Solidária

Plataforma de campanhas e doações da ONG Esperança Solidária (Hackathon FIAP 11NETT).

| Serviço | Papel | Banco |
|---|---|---|
| `ConexaoSolidaria.Api` | Login, doadores, campanhas, intenção de doação e consulta pública | PostgreSQL (`campanhas_db`) |
| `ConexaoSolidaria.Worker` | Consome a fila e atualiza o total arrecadado | MongoDB (`doacoes_db`) |
| `ConexaoSolidaria.Web` | Site em Blazor. Usa só a API | Nenhum |

A API e o Worker têm repositórios separados. Este é o da API e também guarda o site, o `docker-compose.yml`, os arquivos do Kubernetes e o script de demonstração. O outro é o do [Worker](https://github.com/P4uleira/Conexao-Solidaria-FIAP-Worker).

A API valida a doação, publica `DoacaoRecebidaEvent` no RabbitMQ e responde 202. O Worker grava a doação e soma o total em uma única transação. A API só lê esse total.

## Rodar localmente

Requisitos: Docker com Compose. Para o script de demonstração, também `curl` e `jq` (no Windows, use Git Bash ou WSL).

1. Clone os dois repositórios lado a lado, com estes nomes de pasta:

   ```bash
   git clone https://github.com/P4uleira/Conexao-Solidaria-FIAP-Api.git
   git clone https://github.com/P4uleira/Conexao-Solidaria-FIAP-Worker.git
   cd Conexao-Solidaria-FIAP-Api
   ```

2. Suba tudo:

   ```bash
   docker compose up --build -d
   ```

3. Espere a resposta `Healthy` dos dois serviços:

   ```bash
   curl http://localhost:8080/health/ready
   curl http://localhost:8081/health/ready
   ```

4. Rode o fluxo completo:

   ```bash
   bash scripts/demo.sh
   ```

| O quê | Endereço | Acesso local |
|---|---|---|
| Site | http://localhost:8082 | gestor inicial, abaixo |
| Swagger da API | http://localhost:8080/swagger | |
| Painel do RabbitMQ | http://localhost:15672 | `conexao` / `conexao-local` |
| Gestor inicial | `POST /api/auth/login` | `gestor@esperancasolidaria.org` / `Gestor@123` |

As senhas do `docker-compose.yml` são só para desenvolvimento. Para apagar tudo, inclusive os dados: `docker compose down -v`.

### Mostrar a mensagem parada na fila

O Worker consome a mensagem em milissegundos. Para vê-la no painel do RabbitMQ:

1. `docker compose stop worker`
2. Envie uma doação pelo Swagger. A fila `doacoes.processamento` mostra 1 mensagem e o total público não muda.
3. `docker compose start worker`. A fila esvazia e o total é atualizado.

### Rodar o código fora do Docker

Com o SDK do .NET 10:

```bash
docker compose up -d postgres mongo rabbitmq
dotnet run --project src/ConexaoSolidaria.Api      # http://localhost:8080
dotnet run --project src/ConexaoSolidaria.Web      # http://localhost:8082
dotnet run --project ../Conexao-Solidaria-FIAP-Worker/src/ConexaoSolidaria.Worker   # http://localhost:8081
dotnet test                                        # não precisa de banco nem de fila
```

## Rodar no Kubernetes

Com Prometheus, Grafana e Zabbix opcional: siga o [passo a passo do Kubernetes](k8s/README.md).

## Site

Feito em Blazor com páginas renderizadas no servidor. O enunciado não pede um site: ele é um extra.

| Página | Acesso |
|---|---|
| `/` (campanhas ativas e total arrecadado), `/cadastro`, `/entrar` | Público |
| `/doar/{id}` | Doador |
| `/gestao` (listar, criar e editar campanhas) | GestorONG |

O token da API fica em um cookie cifrado que o JavaScript não lê. A sessão termina junto com o token, ou quando o contêiner do site é recriado. As datas do formulário valem o dia inteiro no horário de São Paulo.

## Rotas

| Rota | Acesso |
|---|---|
| `POST /api/auth/login` | Público |
| `POST /api/doadores` | Público |
| `GET /api/transparencia/campanhas` | Público |
| `GET` e `POST /api/campanhas`, `GET` e `PUT /api/campanhas/{id}` | GestorONG |
| `POST /api/doacoes` | Doador |

Os dois serviços expõem `/health/live`, `/health/ready` e `/metrics` (Prometheus).

## Configuração

| Variável | Serviço |
|---|---|
| `ConnectionStrings__Campanhas` | API |
| `ConnectionStrings__Doacoes` | API (leitura) e Worker |
| `RabbitMq__Host`, `RabbitMq__Port`, `RabbitMq__User`, `RabbitMq__Password` | API e Worker |
| `Jwt__Key` (mínimo de 32 caracteres), `Jwt__Issuer`, `Jwt__Audience` | API |
| `GestorInicial__Email`, `GestorInicial__Senha` | API |
| `Api__BaseUrl` | Site |

O MongoDB precisa rodar como replica set, mesmo com um nó só, porque o Worker usa transações.

## Contrato do evento

`src/ConexaoSolidaria.Contracts` (evento e nomes das filas) existe nos dois repositórios. Ao mudar um, mude o outro da mesma forma.

## CI

A cada push na `main` e em cada pull request, o GitHub Actions compila, roda os testes e gera as imagens Docker da API e do site. No push na `main`, também publica `ghcr.io/p4uleira/conexao-solidaria-api` e `ghcr.io/p4uleira/conexao-solidaria-web`.

## Suposições

O enunciado não define os pontos abaixo:

- O primeiro GestorONG vem da configuração. O cadastro público cria apenas Doador.
- Só o email é único. Duas contas podem ter o mesmo CPF.
- Uma campanha Ativa com a data de término vencida não recebe doações, mas continua na lista pública até o gestor mudar o status.
- Uma campanha Ativa recebe doações mesmo antes da data de início.
- Uma doação aceita é somada mesmo que a campanha seja cancelada antes de o Worker processá-la.
- Doar é registrar uma intenção: não há pagamento real.

## Falhas

- RabbitMQ fora do ar: a API responde 503 e não aceita a doação. Se a confirmação do broker se perder no caminho, a doação pode ter sido registrada apesar do 503.
- MongoDB fora do ar: a API continua aceitando doações, que esperam na fila. A consulta pública responde 503.
- Mensagem repetida: é ignorada, sem somar de novo.
- Mensagem inválida: vai para a fila `doacoes.processamento.dlq`.
