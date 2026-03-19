# Use Nginx to serve the Blazor WebAssembly app
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["src/BDCDemo.Web/BDCDemo.Web.csproj", "src/BDCDemo.Web/"]
COPY ["src/BDCDemo.Shared/BDCDemo.Shared.csproj", "src/BDCDemo.Shared/"]
RUN dotnet restore "src/BDCDemo.Web/BDCDemo.Web.csproj"
COPY . .
WORKDIR "/src/src/BDCDemo.Web"
RUN dotnet publish "BDCDemo.Web.csproj" -c Release -o /app/publish

FROM nginx:alpine
WORKDIR /usr/share/nginx/html
COPY --from=build /app/publish/wwwroot .
COPY src/BDCDemo.Web/nginx.conf /etc/nginx/nginx.conf
EXPOSE 80
