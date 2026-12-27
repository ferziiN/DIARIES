# 02 — Backend API (.NET 11) — Fase 1

Este documento descreve a implementação da **Fase 1** do backend do **DIARIES**, cobrindo a arquitetura em camadas, segurança (Locker + AES-256-GCM + LGPD), banco de dados PostgreSQL, endpoints REST e como operar/testar localmente.

---

## 1. Estrutura da Solution (`backend/`)

```text
backend/
├── Diaries.slnx                       # Solution principal (.NET 11)
├── Directory.Build.props              # Configurações compartilhadas (net11.0, Nullable, ImplicitUsings)
├── Dockerfile                         # Build multi-stage leve (usuário non-root)
├── .dockerignore
├── src/
│   ├── Diaries.Domain/                # Entidades puras, enums, Value Objects e regras do Locker
│   ├── Diaries.Application/           # Casos de uso (Services), DTOs e contratos (interfaces)
│   ├── Diaries.Infrastructure/        # EF Core + Npgsql, Migrations, AES-256-GCM, PBKDF2 e JWT
│   └── Diaries.API/                   # Controllers REST, Auth JWT, Middleware global e Scalar OpenAPI
└── tests/
    └── Diaries.Tests/                 # Testes unitários do Locker, AES-256-GCM e fluxo ponta-a-ponta
```

---

## 2. Segurança e Privacidade Implementadas

### 2.1 Padrão Locker (*Privacy by Default*)
- Todo caderno (`Diary`) nasce obrigatoriamente com `IsLocked = true`.
- Um profissional de saúde mental **só consegue ler** um caderno (e suas páginas) ou adicionar anotações clínicas se **todas as 4 condições** forem verdadeiras simultaneamente:
  1. O caderno não está arquivado (`IsArchived == false`);
  2. O caderno está destrancado (`IsLocked == false`);
  3. Existe um vínculo terapêutico ativo (`CareLink.Status == Active`);
  4. Existe um compartilhamento explícito ativo (`DiaryShare.RevokedAtUtc == null`) daquele caderno para aquele profissional.
- **Revogação imediata:** ao trancar o caderno (`POST /api/diaries/{id}/lock`), revogar o compartilhamento (`DELETE /api/diaries/{id}/shares/{professionalId}`) ou revogar o vínculo (`POST /api/care-links/{id}/revoke`), o acesso do profissional é cortado instantaneamente na API (`403 Forbidden`).

### 2.2 Criptografia em Repouso (AES-256-GCM + AAD)
- O texto das páginas (`diary_pages`) e das anotações clínicas (`clinical_annotations`) é cifrado na camada de aplicação antes de ser salvo no PostgreSQL em colunas `bytea` (`encrypted_content`, `content_nonce`, `content_tag`, `key_version`).
- Cada escrita gera um **nonce criptográfico aleatório de 12 bytes** (nunca reutilizado).
- Cada registro vincula seu próprio identificador como **AAD (*Associated Authenticated Data*)**, impedindo que um bloco cifrado seja trocado entre linhas no banco de dados sem disparar erro de integridade.
- A API executa validação **fail-fast** na inicialização: recusa subir caso `ENCRYPTION_MASTER_KEY` esteja ausente, malformada ou igual à chave placeholder zerada (`AAAA...`).

### 2.3 Visibilidade de Anotações Clínicas
- Anotações com `isVisibleToPatient = true` (orientações terapêuticas) aparecem para o paciente e para o profissional autor.
- Anotações com `isVisibleToPatient = false` (notas privadas clínicas) são visíveis **apenas para o profissional autor** — nunca retornadas ao paciente nem a outros profissionais.

### 2.4 Trilha de Auditoria (`audit_logs`)
- Ações sensíveis (cadastro, login, solicitações/aceite/revogação de `CareLink`, criar/destrancar/trancar/compartilhar/revogar caderno, visualização pelo profissional, operações em páginas e anotações) são gravadas na tabela `audit_logs` sem nunca armazenar conteúdo em texto puro.
- O paciente pode consultar seu histórico completo via `GET /api/audit-logs`.

---

## 3. Endpoints REST da Fase 1

| Módulo | Método | Rota | Perfil | Descrição |
| :--- | :--- | :--- | :--- | :--- |
| **Saúde** | `GET` | `/health` ou `/api/health` | Público | Verifica API e conexão com PostgreSQL |
| **Auth** | `POST` | `/api/auth/register` | Público | Cria conta (`Patient` ou `Professional`) |
| **Auth** | `POST` | `/api/auth/login` | Público | Autentica e retorna JWT Bearer |
| **Auth** | `GET` | `/api/auth/me` | Autenticado | Perfil do usuário logado |
| **CareLinks** | `POST` | `/api/care-links` | Autenticado | Solicita vínculo pelo e-mail da contraparte |
| **CareLinks** | `GET` | `/api/care-links` | Autenticado | Lista vínculos do usuário |
| **CareLinks** | `POST` | `/api/care-links/{id}/accept` | Autenticado | Aceita vínculo pendente (somente a contraparte) |
| **CareLinks** | `POST` | `/api/care-links/{id}/revoke` | Autenticado | Revoga vínculo e todos os shares ativos ligados a ele |
| **Diaries** | `POST` | `/api/diaries` | Patient | Cria novo caderno (nasce trancado) |
| **Diaries** | `GET` | `/api/diaries` | Patient | Lista cadernos do paciente |
| **Diaries** | `GET` | `/api/diaries/shared` | Professional | Lista apenas cadernos destrancados e liberados para ele |
| **Diaries** | `GET` | `/api/diaries/{id}` | Ambos | Detalhes do caderno (audita leitura do profissional) |
| **Diaries** | `PUT` | `/api/diaries/{id}` | Patient | Atualiza título, descrição e cor |
| **Diaries** | `DELETE` | `/api/diaries/{id}` | Patient | Arquiva e tranca o caderno |
| **Diaries** | `POST` | `/api/diaries/{id}/unlock` | Patient | Destranca o caderno no Locker |
| **Diaries** | `POST` | `/api/diaries/{id}/lock` | Patient | Tranca o caderno (bloqueio imediato) |
| **Diaries** | `POST` | `/api/diaries/{id}/shares` | Patient | Compartilha caderno destrancado com profissional vinculado |
| **Diaries** | `DELETE` | `/api/diaries/{id}/shares/{professionalId}` | Patient | Revoga compartilhamento específico |
| **Pages** | `POST` | `/api/diaries/{diaryId}/pages` | Patient | Cria página criptografada (com humor opcional 1–5) |
| **Pages** | `GET` | `/api/diaries/{diaryId}/pages` | Ambos | Lista páginas decifradas (audita leitura do profissional) |
| **Pages** | `GET` | `/api/diaries/{diaryId}/pages/{pageId}` | Ambos | Lê uma página específica |
| **Pages** | `PUT` | `/api/diaries/{diaryId}/pages/{pageId}` | Patient | Atualiza página (gera novo nonce AES-GCM) |
| **Pages** | `DELETE` | `/api/diaries/{diaryId}/pages/{pageId}` | Patient | Remove página |
| **Annotations** | `POST` | `/api/diaries/{diaryId}/annotations` | Professional | Cria anotação clínica criptografada (visível ou privada) |
| **Annotations** | `GET` | `/api/diaries/{diaryId}/annotations` | Ambos | Lista anotações respeitando regra de visibilidade |
| **Annotations** | `PUT` | `/api/diaries/{diaryId}/annotations/{id}` | Professional | Edita anotação do próprio autor |
| **Annotations** | `DELETE` | `/api/diaries/{diaryId}/annotations/{id}` | Professional | Remove anotação do próprio autor |
| **Audit** | `GET` | `/api/audit-logs?page=1&pageSize=25` | Patient | Consulta trilha de auditoria paginada (LGPD) |

---

## 4. Como Rodar, Testar e Aplicar Migrations

### Rodar localmente (com PostgreSQL no Docker)
```powershell
# 1. Garantir PostgreSQL rodando
docker compose up -d postgres

# 2. Executar a API localmente (lê o .env da raiz automaticamente)
dotnet run --project backend/src/Diaries.API
```
Com a API rodando em modo `Development`:
- **Healthcheck:** `http://localhost:5080/health`
- **Documentação interativa (Scalar):** `http://localhost:5080/scalar/v1`
- **OpenAPI JSON:** `http://localhost:5080/openapi/v1.json`

### Rodar tudo via Docker (PostgreSQL + API)
```powershell
docker compose up -d --build
```

### Rodar os testes automatizados
```powershell
dotnet test backend/Diaries.slnx
```

### Criar e aplicar novas Migrations (EF Core)
```powershell
# Criar nova migration
dotnet tool run dotnet-ef migrations add NomeDaMigration `
  --project backend/src/Diaries.Infrastructure `
  --startup-project backend/src/Diaries.API `
  --output-dir Persistence/Migrations

# Aplicar migrations no PostgreSQL configurado no .env
dotnet tool run dotnet-ef database update `
  --project backend/src/Diaries.Infrastructure `
  --startup-project backend/src/Diaries.API
```
