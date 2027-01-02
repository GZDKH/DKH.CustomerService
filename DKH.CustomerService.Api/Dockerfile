# syntax=docker/dockerfile:1
# See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

ARG DKH_PACKAGE_HELPERS=registry.xnata.com/gzdkh/infra/dkh.infrastructure@sha256:bcdf400e937b5dab486f9c49f1c1e3fce56c9c8ba57456f587c1937ae57fc736
ARG DKH_HELPERS_PLATFORM=linux/amd64

# This stage is used when running from VS in fast mode (Default for Debug configuration)
FROM mcr.microsoft.com/dotnet/aspnet:11.0.1@sha256:7307feb1b08419ff3d001b9f0280fbc090f5ec31f8de3caddac5b460e9e284a9 AS base
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
USER $APP_UID
WORKDIR /app
EXPOSE 5010

FROM --platform=$DKH_HELPERS_PLATFORM ${DKH_PACKAGE_HELPERS} AS dkh_packages

# This stage is used to build the service project
FROM mcr.microsoft.com/dotnet/sdk:11.0.101@sha256:d50f6bd1a60bcc7a16eb0ea542e5663a7ddba5308a35f106c53e5c4465873831 AS build
ARG BUILD_CONFIGURATION=Release
ENV DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1 \
  DOTNET_CLI_TELEMETRY_OPTOUT=1

# Fix for gRPC protoc segfault on arm64: install system protobuf-compiler
# On amd64, bundled protoc works fine, so skip installation
RUN if [ "$(uname -m)" = "aarch64" ] || [ "$(uname -m)" = "arm64" ]; then \
  echo "==> Installing system protoc for arm64 to fix Grpc.Tools segfault"; \
  apt-get update && \
  apt-get install -y --no-install-recommends protobuf-compiler && \
  rm -rf /var/lib/apt/lists/* && \
  protoc --version; \
  else \
  echo "==> Using bundled Grpc.Tools protoc on $(uname -m)"; \
  fi

WORKDIR /src
COPY ["Directory.Packages.props", "."]
COPY ["Directory.Build.props", "."]
COPY ["global.json", "."]
COPY ["nuget.config", "."]

COPY ["project.props", "."]

COPY --from=dkh_packages /nuget/ /tmp/

# Install Cloudflare Origin CA cert (if provided) for HTTPS trust to GitLab registry
RUN --mount=type=secret,id=cloudflare_ca \
    if [ -f /run/secrets/cloudflare_ca ]; then \
        cp /run/secrets/cloudflare_ca /usr/local/share/ca-certificates/cloudflare-origin-ca.crt && \
        update-ca-certificates 2>/dev/null; \
    fi

COPY ["DKH.CustomerService.Api/DKH.CustomerService.Api.csproj", "DKH.CustomerService.Api/"]
COPY ["DKH.CustomerService.Application/DKH.CustomerService.Application.csproj", "DKH.CustomerService.Application/"]
COPY ["DKH.CustomerService.Contracts/DKH.CustomerService.Contracts.csproj", "DKH.CustomerService.Contracts/"]
COPY ["DKH.CustomerService.Domain/DKH.CustomerService.Domain.csproj", "DKH.CustomerService.Domain/"]
COPY ["DKH.CustomerService.Infrastructure/DKH.CustomerService.Infrastructure.csproj", "DKH.CustomerService.Infrastructure/"]
RUN --mount=type=secret,id=github_nuget_username \
    --mount=type=secret,id=github_nuget_token \
    --mount=type=secret,id=gitlab_nuget_username \
    --mount=type=secret,id=gitlab_nuget_token \
    --mount=type=cache,target=/root/.nuget/packages,sharing=locked \
    RUNTIME_ID=$(if [ "$(uname -m)" = "aarch64" ] || [ "$(uname -m)" = "arm64" ]; then echo "linux-arm64"; else echo "linux-x64"; fi) && \
    if [ -f /usr/bin/protoc ]; then export PROTOBUF_PROTOC=/usr/bin/protoc; fi && \
    bash /tmp/configure-nuget-restore.sh /src/nuget.config "DKH.CustomerService.Api/DKH.CustomerService.Api.csproj" -r $RUNTIME_ID /p:PublishReadyToRun=true
COPY . .

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
WORKDIR "/src/DKH.CustomerService.Api"
RUN --mount=type=secret,id=github_nuget_username \
    --mount=type=secret,id=github_nuget_token \
    --mount=type=secret,id=gitlab_nuget_username \
    --mount=type=secret,id=gitlab_nuget_token \
    --mount=type=cache,target=/root/.nuget/packages,sharing=locked \
    RUNTIME_ID=$(if [ "$(uname -m)" = "aarch64" ] || [ "$(uname -m)" = "arm64" ]; then echo "linux-arm64"; else echo "linux-x64"; fi) && \
    if [ -f /usr/bin/protoc ]; then export PROTOBUF_PROTOC=/usr/bin/protoc; fi && \
    bash /tmp/configure-nuget-restore.sh /src/nuget.config "./DKH.CustomerService.Api.csproj" -r $RUNTIME_ID /p:PublishReadyToRun=true && \
    dotnet publish "./DKH.CustomerService.Api.csproj" --no-restore -c $BUILD_CONFIGURATION -o /app/publish -r $RUNTIME_ID /p:UseAppHost=false /p:PublishReadyToRun=true

RUN sh /tmp/split-dotnet-publish-layers.sh /app/publish /app/layers "DKH."

FROM base AS final
WORKDIR /app
COPY --from=publish /app/layers/deps/ ./
COPY --from=publish /app/layers/app/ ./
ENTRYPOINT ["dotnet", "DKH.CustomerService.Api.dll"]
