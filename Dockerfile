FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# La app son tres proyectos: servidor (BlazorApp1_Gtos), interfaz WebAssembly
# (BlazorApp1_Gtos.Client) y modelos compartidos (BlazorApp1_Gtos.Shared).
# Primero solo los .csproj, para que la restauración quede en caché.
COPY BlazorApp1_Gtos/BlazorApp1_Gtos.csproj BlazorApp1_Gtos/
COPY BlazorApp1_Gtos.Client/BlazorApp1_Gtos.Client.csproj BlazorApp1_Gtos.Client/
COPY BlazorApp1_Gtos.Shared/BlazorApp1_Gtos.Shared.csproj BlazorApp1_Gtos.Shared/
RUN dotnet restore BlazorApp1_Gtos/BlazorApp1_Gtos.csproj

COPY BlazorApp1_Gtos/ BlazorApp1_Gtos/
COPY BlazorApp1_Gtos.Client/ BlazorApp1_Gtos.Client/
COPY BlazorApp1_Gtos.Shared/ BlazorApp1_Gtos.Shared/
RUN dotnet publish BlazorApp1_Gtos/BlazorApp1_Gtos.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "BlazorApp1_Gtos.dll"]
