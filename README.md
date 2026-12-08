# RAG Services Backend

This project provides a RAG (Retrieval-Augmented Generation) backend service using Qdrant for vector storage and Ollama for language model inference.

## Getting Started

Follow these steps to run the application:

### Start all services (Qdrant, SQL Server, Ollama)
```bash
docker compose -f docker/docker-compose.yml up -d
```

The `ollama-pull` service automatically downloads the `llama3` model on the first start (about 4.7 GB; models are stored in `docker/ollama-data/`). Check progress with:
```bash
docker compose -f docker/docker-compose.yml logs -f ollama-pull
```

### Keycloak authentication

The `keycloak` service runs on `http://localhost:8180` (admin console: `admin` / `Pass.123!`). Keycloak data is persisted in `docker/keycloak-data/`.

The `keycloak-init` service runs after Keycloak starts and configures the `master` realm with `docker/keycloak/config/configure.sh`. It is idempotent, so it is safe to run on every `docker compose up`. It:

- deletes the legacy client `rag-local` if it exists,
- creates or updates the clients from `docker/keycloak/config/rag-local-ui.json` and `rag-local-api.json`,
- creates user `john.doe` if missing and sets the password to `Pass.123!`.

| Object | Settings |
| --- | --- |
| Client `rag-local-ui` | Public (Client authentication: Off). Standard flow with PKCE `S256`. Redirect and post logout URIs: `http://localhost:5233/*`, `https://localhost:7112/*`. A Blazor WASM app cannot keep a secret, so the UI client is public. |
| Client `rag-local-api` | Confidential (Client authentication: On). Service accounts enabled, used for client credentials. The development secret is `rag-local-api-dev-secret`. |
| User `john.doe` | Password `Pass.123!`. |

To run only the configuration again: `docker compose -f docker/docker-compose.yml up keycloak-init`.


#### Logging in to the UI

1. Open the UI (`http://localhost:5233`) and click the Keycloak sign-in button.
2. Log in as `john.doe` / `Pass.123!`.
3. Sign-out returns you to the main page.

The UI offers both Google and Keycloak sign-in; the API accepts tokens from either provider.

#### Getting the `rag-local-api` secret

The secret is the value you set in the **Credentials** tab of `rag-local-api` (the development template `docker/keycloak/config/rag-local-api.json` uses `rag-local-api-dev-secret`). To read it from the admin console, open **Clients > rag-local-api > Credentials** and copy the **Client secret**.

To call `/ingest` with a client-credentials token:

```bash
TOKEN=$(curl -s -X POST http://localhost:8180/realms/master/protocol/openid-connect/token \
  -d grant_type=client_credentials \
  -d client_id=rag-local-api \
  -d client_secret=<rag-local-api-secret> | jq -r .access_token)

curl -X POST http://localhost:5000/ingest -H "Authorization: Bearer $TOKEN"
```

### Ingest Documents

1. Place your files in the `docs/` folder
2. Call endpoint /ingest (requires a token, see [Getting the `rag-local-api` secret](#getting-the-rag-local-api-secret)):
```bash
POST http://localhost:5000/ingest
```

### Call /ask endpoint

Call endpoint /ask
```bash
POST http://localhost:5000/ask

{
  "question": "Can I return after 14 days?"
}
```

example of generated asnwer by Ollama based on data fdrom qdrant:

```bash
{
  "answer": "Yes, you can return the product. The refund policy states that customers can return products within 69 days, and since 14 days is less than 69 days, you are still within the allowed timeframe for a return."
}
```

## Prerequisites

- Docker (Qdrant, SQL Server and Ollama run as containers; a local Ollama install is not required)
- .NET SDK
- Documents to ingest in the `docs/` folder

## Architecture

The project consists of multiple services:
- **Qdrant**: Vector database for storing document embeddings
- **Ollama**: Local language model for generating responses
- **Ingest Service**: Processes and stores documents
- **API Service**: Provides REST endpoints for querying
- **Chat UI**: User interface for interacting with the system