# 00 — Arquitetura e Decisões do Projeto DIARIES

Este documento registra a arquitetura oficial do **DIARIES** e as principais decisões técnicas (**ADRs — Architecture Decision Records**) tomadas ao longo do projeto.

---

## 1. Visão Geral do Sistema

O **DIARIES** atende dois perfis de usuários com experiências distintas, consumindo uma única API centralizada:

1. **Paciente (Web + App Android):** escreve em cadernos privados (*Diaries*) compostos por múltiplas páginas (*Pages*). Todo caderno nasce **trancado (`IsLocked = true`)**. O paciente pode se vincular a um profissional de saúde mental e escolher quais cadernos deseja destrancar e compartilhar.
2. **Profissional de Saúde Mental (Web Desktop):** após vínculo aceito pelo paciente, visualiza exclusivamente os cadernos liberados para ele e pode adicionar **anotações clínicas** (*Clinical Annotations*) — tanto orientações visíveis para o paciente quanto notas privadas do próprio profissional.

---

## 2. Arquitetura em Camadas (Backend .NET)

Utilizamos um **Monólito Modular com Clean Architecture simplificada** em 4 projetos:

- `Diaries.Domain`: entidades puras (`User`, `CareLink`, `Diary`, `DiaryPage`, `DiaryShare`, `ClinicalAnnotation`, `AuditLog`), enums e regras de negócio do **Locker**. Não depende de banco de dados nem de frameworks.
- `Diaries.Application`: casos de uso (Services/Handlers), DTOs de entrada/saída, validações e interfaces de repositórios/criptografia.
- `Diaries.Infrastructure`: implementação concreta com **Entity Framework Core + Npgsql (PostgreSQL)**, migrations, serviço de criptografia **AES-256-GCM** e geração de JWT.
- `Diaries.API`: camada HTTP (Controllers, filtros, middlewares de tratamento global de erros, CORS, OpenAPI/Swagger e autenticação).

---

## 3. Princípios de Segurança e Privacidade (LGPD)

Por tratar de dados sensíveis relacionados à saúde mental:

1. **Privacy by Default (Privado por Padrão):** todo caderno criado nasce trancado (`IsLocked = true`).
2. **Compartilhamento Explícito e Direcionado:** destrancar um caderno só concede leitura ao(s) profissional(is) vinculados e explicitamente autorizados via `DiaryShare`.
3. **Revogação Imediata:** ao trancar o caderno novamente ou revogar um `CareLink`, o acesso do profissional é bloqueado imediatamente na API.
4. **Criptografia em Repouso:** o texto das páginas e das anotações clínicas é criptografado com **AES-256-GCM** na camada de aplicação antes de ser salvo no PostgreSQL (`bytea`).
5. **Trilha de Auditoria (`AuditLogs`):** ações sensíveis (destrancar, trancar, visualizar caderno compartilhado, adicionar anotação) geram registro de auditoria consultável pelo paciente.

---

## 4. Registro de Decisões Arquiteturais (ADRs)

### ADR-001: C# / ASP.NET Core como Backend
- **Decisão:** Utilizar C# com ASP.NET Core.
- **Motivo:** Forte afinidade do autor, tipagem estática que protege projetos grandes, excelente performance e baixo consumo de memória dentro do limite de 512 MB do Render gratuito.

### ADR-002: Vue 3 + Capacitor para Web e Android
- **Decisão:** Construir a interface em Vue 3 + TypeScript + Tailwind CSS e empacotar o aplicativo Android usando Capacitor.
- **Motivo:** Permite entrar no desenvolvimento mobile Android pela primeira vez reaproveitando ~85–90% do código Web, mantendo acesso a recursos nativos (biometria, notificações, armazenamento seguro) sem duplicar o esforço de manutenção. Como a API é desacoplada, o app mobile poderá ser reescrito no futuro em outra tecnologia sem afetar o backend.

### ADR-003: PostgreSQL (Docker Local + Aiven Free)
- **Decisão:** Utilizar PostgreSQL em vez de SQL Server na Fase 1.
- **Motivo:** O Aiven não suporta SQL Server e oferece PostgreSQL no plano gratuito (plataforma já conhecida pelo autor). Além disso, o PostgreSQL consome pouca RAM em Docker, facilitando tanto o desenvolvimento local quanto a futura migração para uma VPS econômica.

### ADR-004: Monorepo Privado + GitHub Actions
- **Decisão:** Manter `backend/`, `web/`, `docs/` e `infra/` em um único repositório privado no GitHub com pipelines de CI/CD.
- **Motivo:** Simplifica versionamento, revisão e automação de testes para um desenvolvedor solo, garantindo qualidade antes de cada deploy.
