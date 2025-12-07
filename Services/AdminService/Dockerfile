FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /App

COPY . ./

RUN dotnet restore
RUN dotnet publish -c Release -o out

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /App
COPY --from=build /App/out .
COPY --from=build /App/Properties ./Properties

EXPOSE 8080

RUN apt-get update && apt-get install -y curl


RUN adduser --disabled-password --gecos "" appuser
USER appuser
ENTRYPOINT ["dotnet", "AdminService.dll"]
