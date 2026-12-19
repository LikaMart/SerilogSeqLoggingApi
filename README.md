# Web API: ლოგირება Serilog-ით და Seq-ით

![.NET Build and Test](https://github.com/LikaMart/SerilogSeqLoggingApi/actions/workflows/dotnet.yml/badge.svg)

ASP.NET Core 8 Web API, რომელშიც გამართულია ლოგირება:
- **Serilog**: ლოგები Console-ში და **Seq**-ში (`http://localhost:5341`);
- **HTTP მოთხოვნების ლოგი**: Method, Path, Status Code, დრო (ms), მომხმარებელი;
- **შეცდომების ლოგი**: ყველა Exception Error დონით, stack trace-ით;
- **ActionLog ცხრილი** (SQL Server): მომხმარებლის მოქმედებები (შექმნა, შეცვლა, წაშლა, ავტორიზაცია).

## Serilog-ის კონფიგურაცია
`appsettings.json`:
```json
"Serilog": {
  "Using": [ "Serilog.Sinks.Console", "Serilog.Sinks.Seq" ],
  "MinimumLevel": { "Default": "Information", "Override": { "Microsoft.AspNetCore": "Warning" } },
  "WriteTo": [
    { "Name": "Console" },
    { "Name": "Seq", "Args": { "serverUrl": "http://localhost:5341" } }
  ],
  "Enrich": [ "FromLogContext" ],
  "Properties": { "Application": "LoggingApi" }
}
```
`Program.cs`:
```csharp
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

app.UseSerilogRequestLogging(options =>
{
    options.MessageTemplate =
        "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms (user: {UserId})";
});
app.UseMiddleware<ExceptionHandlingMiddleware>();   // Exception -> LogError + 500 ProblemDetails
```

ლოგის მაგალითი:
```
[02:25:47 INF] HTTP POST /api/products responded 201 in 66.2544 ms (user: admin)
[02:25:47 INF] User admin performed Create on Product: Created product #1 'Laptop' (price 2500, qty 3)
[02:25:47 ERR] Unhandled exception on GET /api/diagnostics/error
[02:25:47 ERR] HTTP GET /api/diagnostics/error responded 500 in 7.8776 ms (user: anonymous)
```

## ActionLog ცხრილი
| სვეტი | ტიპი | აღწერა |
|-------|------|--------|
| Id | int | Primary key |
| UserId | nvarchar(100) | ვინ შეასრულა (JWT-დან) |
| Action | nvarchar(50) | Create, Update, Delete, Login, LoginFailed |
| EntityName | nvarchar(100) | Product, User |
| Description | nvarchar(500) | დეტალები |
| Timestamp | datetime2 | დრო (UTC) |

`ActionLogService` ჩანაწერს ინახავს ბაზაში **და** იმავე მოქმედებას წერს Serilog-ში, ამიტომ ის Seq-შიც ჩანს.

## Endpoint-ები
| მეთოდი | მისამართი | ავტორიზაცია | ActionLog |
|--------|-----------|-------------|-----------|
| POST | `/api/auth/login` | არა | Login / LoginFailed |
| GET | `/api/products` | არა | |
| GET | `/api/products/{id}` | არა | |
| POST | `/api/products` | JWT | Create |
| PUT | `/api/products/{id}` | JWT | Update |
| DELETE | `/api/products/{id}` | JWT | Delete |
| GET | `/api/action-logs?userId=&action=` | JWT | (ცხრილის ნახვა) |
| GET | `/api/diagnostics/error` | არა | სატესტო Exception (500) |
| GET | `/api/diagnostics/levels` | არა | ლოგები ყველა დონეზე |

სადემონსტრაციო მომხმარებლები (`appsettings.json` -> `DemoUsers`): `admin / admin123`, `lika / lika123`.

## გაშვება
1. **Seq**: ჩამოტვირთე და დააინსტალირე https://datalust.co/download (ინსტალაციისას პორტი დატოვე `5341`).
   გახსენი `http://localhost:5341`.
2. **SQL Server**: საჭიროების შემთხვევაში შეცვალე `ConnectionStrings:Default` `appsettings.json`-ში.
   ბაზა და ცხრილები ავტომატურად შეიქმნება გაშვებისას (EF Core მიგრაცია).
3. API:
   ```bash
   cd src/LoggingApi
   dotnet run
   ```
4. Swagger: `http://localhost:5130/swagger`
   - `POST /api/auth/login` -> დააკოპირე `token` -> **Authorize** ღილაკი;
   - შექმენი / შეცვალე / წაშალე პროდუქტი;
   - გამოიძახე `/api/diagnostics/error`.
5. **Seq**-ში ჩანს ყველა მოთხოვნა და შეცდომა. სასარგებლო ფილტრები:
   - `StatusCode >= 400`
   - `@Level = 'Error'`
   - `Action = 'Delete'`
   - `UserId = 'admin'`
6. ActionLog ცხრილი: `GET /api/action-logs` ან SQL-ით:
   ```sql
   SELECT * FROM ActionLog ORDER BY Timestamp DESC
   ```

## ტესტები
```bash
dotnet test
```
ინტეგრაციული ტესტები (InMemory ბაზით): CRUD + ActionLog-ში Create/Update/Delete/Login ჩანაწერები,
წარუმატებელი ავტორიზაცია (401 + LoginFailed), ტოკენის გარეშე ჩაწერა (401), ვალიდაცია (400), Exception (500).
