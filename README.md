# Retry og circuit breaker i checkout

Eksamensprojekt i System Integration. Projektet skal undersøge, hvordan retry, timeout og en circuit breaker påvirker svartiden i checkout og antallet af HTTP-kald til en langsom anbefalingsservice.

Skelettet består af to ASP.NET Core Minimal APIs: `CheckoutService` og `RecommendationService`. Begge har et health-endpoint. De kalder endnu ikke hinanden.

## Kør lokalt

Brug .NET 10 SDK. Byg løsningen fra repositoryets rod:

```bash
dotnet build SysExam.slnx
```

Start hver service i sin egen terminal fra samme mappe:

```bash
dotnet run --project src/CheckoutService -- --urls http://localhost:5101
```

```bash
dotnet run --project src/RecommendationService -- --urls http://localhost:5102
```

Kontrollér, at begge svarer:

```bash
curl http://localhost:5101/health
curl http://localhost:5102/health
```

Hvert svar indeholder servicens navn og status `ok`.
