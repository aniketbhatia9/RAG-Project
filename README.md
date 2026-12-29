# PolicyRag

[![CI](https://github.com/aniketbhatia9/RAG-Project/actions/workflows/ci.yml/badge.svg)](https://github.com/aniketbhatia9/RAG-Project/actions/workflows/ci.yml)

An ASP.NET Core API that answers questions from policy documents and cites its source. If the documents don't contain the answer, it says so.

This is a learning project. The sample policy is fictional.

## How it works

1. **Index:** a document is split into overlapping chunks. Each chunk is turned into a 768-number vector and saved in PostgreSQL with pgvector.
2. **Retrieve:** a question is embedded the same way, and the 3 closest chunks are found by cosine distance.
3. **Answer:** the language model gets only those chunks. The API rejects any answer that doesn't cite a chunk it was sent.

This reduces made-up answers but can't rule them out, so the source text is returned with every answer.

## Built with

.NET 10, PostgreSQL + pgvector, Gemini through `Microsoft.Extensions.AI`, xUnit, Docker and GitHub Actions.

## Run it

You need Docker and a [Gemini API key](https://aistudio.google.com/apikey).

1. Copy `.env.example` to `.env`. Set a database password and your key.
2. Start the database and API:
   ```
   docker compose --profile app up --build
   ```
3. Add the sample policy and ask a question (PowerShell):
   ```powershell
   $api = "http://localhost:8088"
   $doc = @{ source = "leave-policy.txt"; text = [IO.File]::ReadAllText("$PWD/samples/leave-policy.txt") } | ConvertTo-Json
   Invoke-RestMethod "$api/api/documents" -Method Post -ContentType "application/json" -Body $doc

   $question = @{ question = "Do I need a doctor's note if I'm ill?" } | ConvertTo-Json
   Invoke-RestMethod "$api/api/ask" -Method Post -ContentType "application/json" -Body $question
   ```

Run the tests with `dotnet test`. They use fakes, so they need no key or database.

## Endpoints

| Endpoint | What it does |
|---|---|
| `POST /api/documents` | Adds or replaces a document |
| `POST /api/search` | Returns the closest chunks |
| `POST /api/ask` | Answers a question with its sources |
| `POST /api/chunks/preview` | Shows how text would be split |
| `GET /health` | Shows that the API is running |

## Known limits

- There is no authentication yet, so don't expose it to the internet.
- Text is split by word count, so a chunk can cross section headings.
- Gemini's free tier may use submitted text to improve Google's products. Don't send private documents.
