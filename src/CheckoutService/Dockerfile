FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY CheckoutService.csproj .
RUN dotnet restore CheckoutService.csproj
COPY . .
RUN dotnet publish CheckoutService.csproj -c Release --no-restore -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "CheckoutService.dll"]
