FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Notification.slnx .
COPY src/Notification.Domain/Notification.Domain.csproj src/Notification.Domain/
COPY src/Notification.Application/Notification.Application.csproj src/Notification.Application/
COPY src/Notification.Infrastructure/Notification.Infrastructure.csproj src/Notification.Infrastructure/
COPY src/Notification.Worker/Notification.Worker.csproj src/Notification.Worker/

RUN dotnet restore src/Notification.Worker/Notification.Worker.csproj

COPY src/ src/
RUN dotnet publish src/Notification.Worker/Notification.Worker.csproj \
    -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "Notification.Worker.dll"]
