# 01 — Guia Prático de Docker (DIARIES)

Este guia foi escrito para você **entender o Docker de verdade** e conseguir operar e fazer manutenções manuais no **DIARIES** (tanto no seu Windows quanto na futura VPS Linux) sem depender de decorar comandos.

---

## 1. Os 5 Conceitos Fundamentais (Sem Enrolação)

| Conceito | Analogia do dia a dia | O que é na prática no DIARIES |
| :--- | :--- | :--- |
| **Imagem (`Image`)** | A *receita* ou o *instalador* congelado | Ex.: `postgres:16-alpine` (um Linux minúsculo já com o PostgreSQL 16 instalado). É somente leitura. |
| **Container** | O *prato pronto* rodando na cozinha | Uma instância em execução de uma imagem. Ex.: `diaries-postgres`. Você pode criar, parar, reiniciar ou apagar containers em segundos. |
| **Volume** | Um *HD externo* plugado no container | Se você apagar um container, tudo dentro dele some. O **Volume** (`diaries_pg_data`) guarda os dados do PostgreSQL **fora** do container para nunca perder seus dados. |
| **Rede (`Network`)** | Um *roteador privado* só do projeto | A rede `diaries_network` permite que o container da API converse com o banco chamando simplesmente `postgres:5432` (pelo nome do serviço!), sem expor detalhes desnecessários. |
| **Docker Compose** | O *maestro* de vários containers | O arquivo `docker-compose.yml` descreve todos os containers, portas, volumes e variáveis do projeto para subir tudo com um único comando: `docker compose up -d`. |

---

## 2. Pré-requisito no Windows: Instalar WSL 2 + Docker Desktop

No Windows, containers Linux rodam dentro do **WSL 2** (Windows Subsystem for Linux). Como ainda não está instalado na sua máquina, siga estes passos uma única vez:

### Passo 1 — Instalar o WSL 2
1. Abra o **PowerShell como Administrador** (clique direito no menu Iniciar → *Terminal (Administrador)*).
2. Execute:
   ```powershell
   wsl --install
   ```
3. **Reinicie o computador** quando ele pedir.
4. Após reiniciar, se abrir uma janela pedindo usuário e senha do Ubuntu, crie um usuário/senha simples (ex.: `fernando`).

### Passo 2 — Liberar scripts do `npm` no PowerShell (opcional, mas recomendado)
No PowerShell normal (não precisa ser administrador), execute uma vez:
```powershell
Set-ExecutionPolicy -Scope CurrentUser RemoteSigned
```
Isso resolve o erro de `npm.ps1` bloqueado no Windows.

### Passo 3 — Instalar o Docker Desktop
1. Baixe o **Docker Desktop for Windows** no site oficial: https://www.docker.com/products/docker-desktop/
2. Durante a instalação, mantenha marcada a opção **"Use WSL 2 instead of Hyper-V"**.
3. Abra o **Docker Desktop** e aguarde o ícone da baleia ficar verde/estável (*Engine running*).
4. Teste no seu terminal:
   ```powershell
   docker --version
   docker compose version
   ```

---

## 3. Como Funciona o Nosso `docker-compose.yml`

O arquivo `docker-compose.yml` fica na **raiz do projeto** para que o Docker leia automaticamente o arquivo `.env` ao lado dele.

Principais pontos que você precisa saber manter:
- **`ports: "5432:5432"`** → A porta da **esquerda** é a porta no seu Windows; a da **direita** é a porta dentro do container. Se um dia você já tiver outro PostgreSQL usando a porta `5432` no seu PC, basta mudar `POSTGRES_PORT=5433` no `.env` (sem tocar no `docker-compose.yml`!).
- **`volumes: diaries_pg_data:/var/lib/postgresql/data`** → Garante que seus dados sobrevivam a `docker compose down` e atualizações de imagem.
- **`healthcheck`** → Permite que o Docker saiba quando o banco realmente terminou de inicializar e está pronto para receber conexões da API `.NET`.

---

## 4. Cola de Comandos para Manutenção Manual

Execute sempre dentro da pasta raiz do projeto (`C:\Users\Fernando\Desktop\Fernando\Projetos\DIARIES`):

### Dia a dia
```powershell
# Subir os containers em segundo plano (-d = detached)
docker compose up -d

# Ver quais containers estão rodando e se estão "healthy"
docker compose ps

# Ver os logs do PostgreSQL em tempo real (Ctrl + C para sair dos logs sem parar o banco)
docker compose logs -f postgres

# Parar os containers MANTENDO os dados no volume
docker compose down

# Reiniciar apenas um serviço específico
docker compose restart postgres
```

### Entrando no PostgreSQL manualmente (via terminal)
Você não precisa nem instalar o `psql` no Windows — pode usar o que já está dentro do container:
```powershell
# Abrir console SQL interativo dentro do container
docker exec -it diaries-postgres psql -U diaries_user -d diaries_dev
```
Dentro do `psql`, comandos úteis:
- `\dt` → lista todas as tabelas
- `\d nome_da_tabela` → mostra colunas e tipos da tabela
- `\q` → sai do `psql`

### Backup e Restore Manual do Banco (Essencial para Produção / VPS!)
```powershell
# Criar backup (dump) do banco para um arquivo SQL no seu PC
docker exec diaries-postgres pg_dump -U diaries_user -d diaries_dev > backup_diaries.sql

# Restaurar um backup SQL dentro do container
Get-Content backup_diaries.sql | docker exec -i diaries-postgres psql -U diaries_user -d diaries_dev
```

### Cuidados e Limpeza
```powershell
# CUIDADO! O "-v" apaga os VOLUMES (zera o banco de dados inteiro — use só para resetar ambiente de teste)
docker compose down -v

# Ver quanto espaço em disco o Docker está usando
docker system df

# Limpar imagens antigas e cache sem apagar volumes ativos
docker system prune
```

---

## 5. Como Conectar com Ferramentas Visuais (DBeaver / VS Code / pgAdmin)

Com o container rodando (`docker compose up -d`), use estes dados (conforme seu `.env`):
- **Host:** `localhost`
- **Port:** `5432`
- **Database:** `diaries_dev`
- **Username:** `diaries_user`
- **Password:** *(a senha que você colocou em `POSTGRES_PASSWORD` no arquivo `.env`)*
