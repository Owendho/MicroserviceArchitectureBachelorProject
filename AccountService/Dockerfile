# syntax=docker/dockerfile:1
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /source

# 1. Copy project files to allow for cached 'dotnet restore'
# These paths are relative to the Solution Root (the build context)
COPY ["AccountService/AccountService.csproj", "AccountService/"]
COPY ["IqniterMicroservice.Contracts/IqniterMicroservice.Contracts.csproj", "IqniterMicroservice.Contracts/"]

# 2. Restore dependencies for the AccountService
RUN --mount=type=cache,id=account-nuget,target=/root/.nuget/packages \
    dotnet restore "AccountService/AccountService.csproj"

# 3. Copy the source code for BOTH required projects
COPY AccountService/ AccountService/
COPY IqniterMicroservice.Contracts/ IqniterMicroservice.Contracts/

# 4. Build and Publish
ARG TARGETARCH
RUN --mount=type=cache,id=account-nuget,target=/root/.nuget/packages \
    dotnet publish "AccountService/AccountService.csproj" \
    -a ${TARGETARCH/amd64/x64} \
    --use-current-runtime \
    --self-contained false \
    -o /app

# 5. Runtime Stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS final

# --- FIX START: Install ICU libraries and disable Invariant Mode ---
RUN apk add --no-cache icu-libs
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false
# --- FIX END ---

WORKDIR /app

# Copy the published output from the build stage
COPY --from=build /app .

# Use the non-root user for security
USER $APP_UID

ENTRYPOINT ["dotnet", "AccountService.dll"]