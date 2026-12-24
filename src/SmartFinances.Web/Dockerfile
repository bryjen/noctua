# Use the .NET 10 SDK build image
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy all project files before restore to resolve all dependencies
COPY ["src/SmartFinances/SmartFinances.csproj", "src/SmartFinances/"]
COPY ["src/SmartFinances.Ui.Ai/SmartFinances.Ui.Ai.csproj", "src/SmartFinances.Ui.Ai/"]
COPY ["src/SmartFinances.Web/SmartFinances.Web.csproj", "src/SmartFinances.Web/"]
COPY ["src/ShadcnBlazor/src/ShadcnBlazor/ShadcnBlazor.csproj", "src/ShadcnBlazor/src/ShadcnBlazor/"]
RUN dotnet restore "src/SmartFinances.Web/SmartFinances.Web.csproj"

# Copy the rest of the source code
COPY src/ src/
WORKDIR "/src/src/SmartFinances.Web"

# Build and Publish
RUN dotnet build "SmartFinances.Web.csproj" -c Release -o /app/build
RUN dotnet publish "SmartFinances.Web.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Use the lightweight ASP.NET 10 runtime image for the final stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "SmartFinances.Web.dll"]
