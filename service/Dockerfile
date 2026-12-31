FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY src/PizzaOrders.Service/PizzaOrders.Service.csproj src/PizzaOrders.Service/
RUN dotnet restore src/PizzaOrders.Service
COPY src/ src/
RUN dotnet publish src/PizzaOrders.Service --no-restore -o /app

FROM build AS test
COPY PizzaOrders.slnx .
COPY tests/ tests/
RUN dotnet restore
CMD ["dotnet", "test"]

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
RUN mkdir /data && chown $APP_UID /data
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=5080
ENV ConnectionStrings__Orders="Data Source=/data/orders.db"
VOLUME /data
ENTRYPOINT ["dotnet", "PizzaOrders.Service.dll"]
