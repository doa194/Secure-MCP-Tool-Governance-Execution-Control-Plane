# syntax=docker/dockerfile:1
# Multi-stage build shared by all first-party .NET workloads. Each image contains ONLY the published
# output of one project (and its own references): e.g. the agent and Gateway images never contain
# Broker code or Broker credentials. Runtime base: chiseled ASP.NET image (no shell, non-root uid 1654).
ARG SDK_IMAGE=mcr.microsoft.com/dotnet/sdk:10.0.404-noble@sha256:046c6df62a10abcd536338aeefa0aba0faa63d028f35250e50ef62feb2a034db
ARG RUNTIME_IMAGE=mcr.microsoft.com/dotnet/aspnet:10.0.9-noble-chiseled@sha256:f820c4fbfb8bb204c3bbe05c69d48cd039cd0e67aa8f13ac1cec168819b90643

FROM ${SDK_IMAGE} AS build
ARG PROJECT
WORKDIR /src
COPY Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/ src/
RUN dotnet restore "src/${PROJECT}/${PROJECT}.csproj"
RUN dotnet publish "src/${PROJECT}/${PROJECT}.csproj" -c Release -o /app --no-restore /p:UseAppHost=false

FROM ${RUNTIME_IMAGE}
WORKDIR /app
COPY --from=build /app .
USER 1654
ENV DOTNET_gcServer=0 DOTNET_GCHeapHardLimitPercent=0x4B
ENTRYPOINT ["dotnet"]
