# FastFoodBot API

Backend ASP.NET Core Web API para recibir mensajes de Evolution API y gestionar pedidos en memoria.

## Requisitos

- .NET 10 SDK
- Una instancia configurada de Evolution API

## Configuración

Configura estas variables de entorno antes de iniciar la API:

| Variable | Descripción |
| --- | --- |
| `EVOLUTION_API_URL` | URL base de Evolution API |
| `EVOLUTION_API_KEY` | API key enviada en el encabezado `apikey` |
| `INSTANCE_NAME` | Nombre de la instancia de WhatsApp |

Puedes usar [.env.example](./.env.example) como referencia; .NET no carga archivos `.env` automáticamente.

## Ejecutar

```powershell
$env:EVOLUTION_API_URL = "https://tu-servidor-evolution"
$env:EVOLUTION_API_KEY = "tu-api-key"
$env:INSTANCE_NAME = "tu-instancia"
dotnet run
```

Configura el webhook de Evolution API para enviar eventos de mensajes a `POST /webhook`.
Se ignoran los mensajes con `data.key.fromMe: true`. Los pedidos y estados se guardan en memoria y se pierden al reiniciar la aplicación.
