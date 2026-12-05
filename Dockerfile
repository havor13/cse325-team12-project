FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["src/ReminderApp/ReminderApp.csproj", "src/ReminderApp/"]
RUN dotnet restore "src/ReminderApp/ReminderApp.csproj"

COPY . .
WORKDIR "/src/src/ReminderApp"
RUN dotnet publish "ReminderApp.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_HTTP_PORTS=8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "ReminderApp.dll"]