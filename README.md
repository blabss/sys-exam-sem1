# Retry og circuit breaker i checkout

Hvad koster det at vente på produktanbefalinger, når kunden vil videre? `CheckoutService` henter to produktforslag fra `RecommendationService` over HTTP. Checkout viser kun en forhåndsvisning. Der oprettes ingen ordre, og ingen betaling gentages.

## Start med Docker Compose

Kør fra repositoryets rod:

```bash
docker compose up --build -d
curl http://localhost:5101/checkout
```

Checkout kalder `http://recommendations:8080` på Compose-netværket. Kun anbefalingsservicen læser SQLite-filen i volumenet `products`. Tabellen oprettes ved opstart med to produktforslag. Checkout gemmer ingen data. Stop med `docker compose down`; det bevarer volumenet. Start med `STRATEGY=retry docker compose up -d` for at vælge retry alene.

## Gentag forsøget

Med Docker Compose og Python 3:

```bash
python3 tests/experiment.py --compose
```

Testen starter sine egne containere på ledige porte. Den erstatter anbefalingscontaineren og kontrollerer, at den nye instans ser samme databasefil og kan læse produkterne. Derefter tester den svartid, HTTP-status, antal kald og fallback for hver strategi. Til sidst fjerner den sine egne testressourcer uden at ændre demoens volume.

[Docker-målingerne](results/compose.csv) viser én række pr. checkout. De fire langsomme requests gav otte downstream-kald med retry alene og to med circuit breaker. [De tidligere målinger](results/example.csv) stammer fra lokale processer uden database. Vil du teste uden Docker, så kør `dotnet build SysExam.slnx` efterfulgt af `python3 tests/experiment.py` med .NET 10 SDK og Python 3 på Linux eller macOS.

## Prøv manuelt

Start hver kommando i sin egen terminal:

```bash
dotnet run --project src/RecommendationService -- --urls http://localhost:5102
```

```bash
Strategy=protected dotnet run --project src/CheckoutService -- --urls http://localhost:5101
```

Brug `Strategy=retry` for at køre uden circuit breaker og fallback. Begge services har også `GET /health`.

```bash
curl -s http://localhost:5101/checkout
curl -X PUT http://localhost:5102/demo/slow/true
curl -s http://localhost:5101/checkout
curl -s http://localhost:5101/checkout
curl -s http://localhost:5102/demo/count
curl -X PUT http://localhost:5102/demo/slow/false
sleep 2.2
curl -s http://localhost:5101/checkout
```

## Hvor ligger logikken?

- [RecommendationClient](src/CheckoutService/Core/RecommendationClient.cs) bruger Polly til at begrænse hvert forsøg til 150 ms og tillade ét retry. I beskyttet tilstand åbner en delt circuit breaker efter to fejlede forsøg. Efter to sekunder tillader den et prøvekald. Fallback giver en tom liste med `usedFallback: true`.
- [CheckoutController](src/CheckoutService/Controllers/CheckoutController.cs) returnerer en forhåndsvisning eller HTTP 504, hvis retry alene ender i timeout.
- [RecommendationsController](src/RecommendationService/Controllers/RecommendationsController.cs) tæller modtagne kald, også når klienten opgiver. I langsom tilstand venter hvert kald op til 600 ms. Demo-ruterne er kun beregnet til lokale forsøg.

## Vis forsøget til eksamen

Start Docker Compose som beskrevet ovenfor, og åbn [Checkout under pres](http://localhost:5101/). Vælg situation og strategi, og tryk **Vis kald**. Kuglen viser én rejse ad gangen ud fra de gemte Docker-målinger. Fold målingerne ud for at sammenligne begge strategier.
