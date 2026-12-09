# Retry og circuit breaker i checkout

`CheckoutService` henter produktforslag fra `RecommendationService` over HTTP. Forsøget viser, hvad kunden får tilbage, når anbefalingsservicen er langsom: en fejl efter to forsøg eller en checkout uden produktforslag.

## Åbn demoen

Kør fra projektets rod med Docker Compose:

```bash
docker compose up --build -d
```

Åbn [demoen på localhost:5101](http://localhost:5101/). Vælg **Næste langsomme kald** og tryk **Vis kald**. Skift mellem **Retry alene** og **Med circuit breaker** for at se, hvornår kaldet når frem til anbefalingsservicen. Animationen viser gemte målinger, ikke live-trafik.

Stop demoen med:

```bash
docker compose down
```

## Gentag forsøget

Med Docker Compose og Python 3 kan du køre begge strategier fra projektets rod. Testen starter og stopper sine egne containere.

```bash
python3 tests/experiment.py --compose
```

I [Docker-målingerne](results/compose.csv) gav fire langsomme checkouts otte kald til anbefalingsservicen med retry alene. Med circuit breaker nåede kun de første to kald frem. Derefter fik kunden en tom produktliste som fallback. Timeout, retry og circuit breaker er implementeret med Polly i [RecommendationClient.cs](src/CheckoutService/Core/RecommendationClient.cs).
