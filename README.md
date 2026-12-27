# DIARIES

**DIARIES** é uma plataforma de diário emocional privado com foco em **saúde mental** e **experiência do usuário**.

Cada usuário escreve livremente em cadernos (arquivos com múltiplas páginas) que nascem **trancados por padrão (Locker)**. Somente quando o paciente se sente pronto, ele pode destrancar um caderno específico para que um **profissional de saúde mental vinculado** leia e adicione anotações clínicas que ajudem no tratamento — podendo revogar esse acesso a qualquer momento.

---

## Stack Tecnológica

| Camada | Tecnologia |
| :--- | :--- |
| **Backend (API REST)** | C# / ASP.NET Core (.NET 11 / Clean Architecture) |
| **Frontend Web** | Vue 3 + TypeScript + Vite + Tailwind CSS + Pinia |
| **Mobile (Android)** | Vue 3 + Capacitor |
| **Banco de Dados** | PostgreSQL (Docker local / Aiven Free em produção) |
| **Infraestrutura** | Docker + Docker Compose |
| **CI/CD** | GitHub Actions |
| **Deploy** | Render Free (Fase 1) → VPS Linux com Docker (Fase 2) |

---

## Estrutura do Repositório (Monorepo)

```text
DIARIES/
├── .github/workflows/       # Pipelines automatizados (GitHub Actions)
├── docs/                    # Documentação técnica e guias didáticos (PT-BR)
│   ├── 00-arquitetura.md    # Arquitetura, segurança (Locker) e decisões (ADRs)
│   ├── 01-guia-docker.md    # Manual prático de Docker para manutenção manual
│   └── 02-backend-fase1.md  # Documentação técnica da API .NET 11, criptografia e endpoints
├── infra/                   # Configurações de produção (futura VPS) e scripts SQL
├── backend/                 # Solution .NET (C#) — Clean Architecture + Testes
├── web/                     # Aplicação Vue 3 + TypeScript + Capacitor (Web e Android)
├── docker-compose.yml       # Orquestração do ambiente local de desenvolvimento
├── .env.example             # Modelo de variáveis de ambiente (nunca commitar o .env real)
└── .gitignore               # Arquivos ignorados pelo Git
```

---

## Como Rodar Localmente (Resumo Rápido)

1. Copie o arquivo de variáveis de ambiente:
   ```powershell
   Copy-Item .env.example .env
   ```
2. Suba o banco de dados PostgreSQL e a API .NET 11 via Docker:
   ```powershell
   docker compose up -d --build
   ```
3. Acesse a documentação interativa da API em `http://localhost:5080/scalar/v1` e o healthcheck em `http://localhost:5080/health`.
4. Consulte os guias completos em [`docs/01-guia-docker.md`](docs/01-guia-docker.md) e [`docs/02-backend-fase1.md`](docs/02-backend-fase1.md).

---

## Convenções do Projeto

- **Código-fonte:** em **inglês** (classes, tabelas, colunas, rotas, commits técnicos).
- **Comentários e documentação (`/docs`):** em **português (PT-BR)**, sempre explicando o *porquê* das decisões.
- **Segurança:** segredos e senhas nunca vão para o Git — sempre via `.env` local ou variáveis de ambiente no Render/VPS.
