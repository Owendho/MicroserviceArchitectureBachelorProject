# syntax=docker/dockerfile:1
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /source

# 1. Copy project files for ALL dependent projects
# This allows Docker to cache the 'dotnet restore' layer
COPY ["TrainingLogService/TrainingLogService.csproj", "TrainingLogService/"]
COPY ["IqniterMicroservice.Contracts/IqniterMicroservice.Contracts.csproj", "IqniterMicroservice.Contracts/"]

# 2. Restore dependencies
RUN --mount=type=cache,id=trlog-nuget,target=/root/.nuget/packages \
    dotnet restore "TrainingLogService/TrainingLogService.csproj"

# 3. Copy the actual source code for BOTH projects
# We copy only the folders we need to keep the build context clean
COPY TrainingLogService/ TrainingLogService/
COPY IqniterMicroservice.Contracts/ IqniterMicroservice.Contracts/

# 4. Build and Publish
ARG TARGETARCH
RUN --mount=type=cache,id=trlog-nuget,target=/root/.nuget/packages \
    dotnet publish "TrainingLogService/TrainingLogService.csproj" \
    -a ${TARGETARCH/amd64/x64} \
    --use-current-runtime \
    --self-contained false \
    -o /app

# 5. Final Stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS final

# --- FIX START: Install ICU libraries and disable Invariant Mode ---
RUN apk add --no-cache icu-libs
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false
# --- FIX END ---

WORKDIR /app
COPY --from=build /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "TrainingLogService.dll"]