#!/usr/bin/env bash
# Percorre o fluxo completo: login, campanha, cadastro, doação, fila, Worker e consulta pública.
# Uso: bash scripts/demo.sh [URL da API]     Requer curl e jq.
set -euo pipefail

API="${1:-http://localhost:8080}"
GESTOR_EMAIL="${GESTOR_EMAIL:-gestor@esperancasolidaria.org}"
GESTOR_SENHA="${GESTOR_SENHA:-Gestor@123}"
DOADOR_EMAIL="doador.$(date +%s).$$.$RANDOM@example.com"
DOADOR_SENHA="Doador@123"

post() { # caminho, corpo, token opcional
  curl -sS --fail-with-body -X POST "$API$1" -H 'Content-Type: application/json' \
    ${3:+-H "Authorization: Bearer $3"} -d "$2"
}
total() {
  curl -sS --fail-with-body "$API/api/transparencia/campanhas" |
    jq -r --arg id "$CAMPANHA" '.[] | select(.id == $id) | .valorTotalArrecadado'
}

echo "1. Login do gestor"
GESTOR=$(post /api/auth/login "$(jq -n --arg e "$GESTOR_EMAIL" --arg s "$GESTOR_SENHA" '{email:$e, senha:$s}')" | jq -r .token)

echo "2. Criação da campanha"
CAMPANHA=$(post /api/campanhas '{
  "titulo": "Natal Solidário", "descricao": "Brinquedos e ceia para as crianças acolhidas",
  "dataInicio": "2026-01-01T00:00:00Z", "dataFim": "2099-12-31T23:59:59Z",
  "metaFinanceira": 5000, "status": "Ativa" }' "$GESTOR" | jq -r .id)
echo "   Campanha $CAMPANHA, total inicial: $(total)"

echo "3. Cadastro e login do doador"
post /api/doadores "$(jq -n --arg e "$DOADOR_EMAIL" --arg s "$DOADOR_SENHA" \
  '{nomeCompleto:"Pessoa Doadora", email:$e, cpf:"529.982.247-25", senha:$s}')" > /dev/null
DOADOR=$(post /api/auth/login "$(jq -n --arg e "$DOADOR_EMAIL" --arg s "$DOADOR_SENHA" '{email:$e, senha:$s}')" | jq -r .token)

echo "4. Doação de 150.50"
post /api/doacoes "$(jq -n --arg id "$CAMPANHA" '{idCampanha:$id, valorDoacao:150.50}')" "$DOADOR" | jq .

echo "5. Aguardando o Worker"
for _ in $(seq 1 60); do
  if [ "$(total | jq '. == 150.5')" = "true" ]; then
    curl -sS "$API/api/transparencia/campanhas" | jq --arg id "$CAMPANHA" '.[] | select(.id == $id)'
    echo "OK: o Worker atualizou o total."
    exit 0
  fi
  sleep 1
done
echo "ERRO: o total não mudou em 60 segundos. O Worker está no ar?" >&2
exit 1
