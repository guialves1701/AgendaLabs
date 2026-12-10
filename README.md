# AgendaLabs: agendamento de laboratórios

Aplicação **ASP.NET Core MVC (.NET 10)** monolítica para agendar laboratórios de informática.
Autenticação por **cookie** (sem ASP.NET Identity), **EF Core** (SQLite por padrão, SQL Server opcional) e **Bootstrap 5** responsivo.

## Como rodar localmente

```powershell
dotnet run --launch-profile http
```

Acesse http://localhost:5083 e entre com o administrador criado automaticamente:

| E-mail | Senha |
|---|---|
| admin@agendalabs.com | Admin@123 |

> Troque a senha em **menu do usuário → Alterar senha** (ou mude `Seed:AdminPassword` antes do primeiro start).
> O banco SQLite fica em `App_Data/agendalabs.db` e é criado sozinho (`EnsureCreated`), com 3 laboratórios de exemplo.

## Requisitos atendidos

| Requisito | Onde |
|---|---|
| Cadastro de usuários com papéis (Administrador / Professor), nome, e-mail, matrícula, senha | `UsersController` (somente Admin) |
| Laboratórios: número, capacidade, equipamentos | `LabsController` (CRUD Admin, consulta para todos) |
| Agendamento com data, início, fim e motivo, bloqueando conflitos e datas passadas | `BookingsController.Create` |
| Notificações na tela para confirmar/cancelar | Modal de confirmação + toasts (`site.js`, `_Layout`) |
| Cancelamento com justificativa por usuário autorizado (dono ou Admin) | `BookingsController.Cancel` |
| Admin adiciona, edita e remove usuários; permissões por papel | `[Authorize(Roles = ...)]` + validação do cookie a cada requisição |
| Login seguro com e-mail e senha | Cookie HttpOnly, antiforgery global, sessão invalidada se o usuário mudar ou for removido |
| Senhas com hash | PBKDF2-SHA256, 100 mil iterações, salt por usuário (`Services/PasswordHasher.cs`) |
| Integração com envio de e-mails | Azure Communication Services Email (`Services/EmailSender.cs`): avisos de conta criada, agendamento confirmado e cancelado |
| Responsivo (mobile e desktop), navegadores atuais | Bootstrap 5; tabelas viram cards no celular |

### Permissões

- **Administrador**: tudo; gerencia usuários e laboratórios; cancela qualquer agendamento.
- **Professor**: vê laboratórios e agenda; cria agendamentos; cancela só os próprios.

## Configuração (`appsettings.json` ou variáveis de ambiente)

| Chave | Padrão | Observação |
|---|---|---|
| `Database:Provider` | `Sqlite` | `SqlServer` para usar Azure SQL |
| `ConnectionStrings:Default` | `Data Source=agendalabs.db` | caminho relativo vai para `App_Data/` (local) ou `%HOME%/data/` (Azure) |
| `App:TimeZone` | `America/Sao_Paulo` | o Azure roda em UTC; os horários usam este fuso |
| `Seed:AdminEmail` / `Seed:AdminPassword` | admin@agendalabs.com / Admin@123 | só usado quando o banco está vazio |
| `Email:Enabled` | `false` | com `false` os e-mails só aparecem no log |
| `Email:ConnectionString` | | connection string do recurso Communication Services (`endpoint=...;accesskey=...`) |
| `Email:SenderAddress` | | remetente do domínio conectado, ex.: `DoNotReply@xxxx.azurecomm.net` |

No Azure, as chaves aninhadas viram `__` nas App Settings, ex.: `Seed__AdminPassword=...`, `Email__Enabled=true`, `ConnectionStrings__Default=...`.

> Nunca coloque a connection string do ACS no `appsettings.json` versionado: configure-a só nas variáveis de ambiente do App Service (ou em `dotnet user-secrets` localmente).

## E-mail com Azure Communication Services

1. No portal crie um recurso **Email Communication Services** e adicione um domínio (*Azure Managed Domain* é o mais rápido, gera algo como `xxxx.azurecomm.net`).
2. Crie um recurso **Communication Services** e, em *Email → Domains*, conecte o domínio criado.
3. Copie a connection string em *Settings → Keys* do Communication Services.
4. No App Service defina:
   - `Email__Enabled` = `true`
   - `Email__ConnectionString` = connection string copiada
   - `Email__SenderAddress` = `DoNotReply@<seu-dominio>.azurecomm.net`

Para testar localmente sem expor a chave:

```powershell
dotnet user-secrets init
dotnet user-secrets set "Email:Enabled" "true"
dotnet user-secrets set "Email:ConnectionString" "endpoint=https://...;accesskey=..."
dotnet user-secrets set "Email:SenderAddress" "DoNotReply@xxxx.azurecomm.net"
```

O envio usa `WaitUntil.Started` (a requisição não espera a entrega) e falhas apenas geram log, sem afetar o agendamento.

## Deploy no Azure App Service via GitHub

1. Suba este repositório para o GitHub.
2. No portal do Azure crie um **Web App**: Publicar = *Código*, Pilha = **.NET 10 (LTS)**, Linux ou Windows.
3. Em **Centro de Implantação** escolha *GitHub*, selecione repositório e branch. O Azure gera o workflow do GitHub Actions (`dotnet publish` + deploy) sozinho.
4. Em **Configurações → Variáveis de ambiente**, defina pelo menos `Seed__AdminPassword` (antes do primeiro acesso) e as chaves `Email__*` do Azure Communication Services.

**Banco:** com SQLite não precisa configurar nada: no App Service o arquivo vai para `/home/data/agendalabs.db` (Linux) ou `D:\home\data\` (Windows), pasta persistente que não é apagada a cada deploy. Use uma única instância. Para escalar, crie um Azure SQL e defina `Database__Provider=SqlServer` + `ConnectionStrings__Default=<connection string>`; as tabelas são criadas no primeiro start.

## Estrutura

```
Controllers/   Account, Home, Users, Labs, Bookings (a lógica fica nos controllers)
Data/          AppDbContext + DbInitializer (criação do banco e seed)
Models/        Entidades (User, Laboratory, Booking) e ViewModels
Services/      PasswordHasher, EmailSender (ACS), AppClock (fuso), UserPrincipal (claims)
Views/         Razor + Bootstrap
```
