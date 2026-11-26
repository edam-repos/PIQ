# PIQ Web API — the runtime image (WAVE-3.3, DEC-117 / DEC-121).
#
# Build it with the repository's own command, never by hand:
#
#   pwsh -File tools/Build-PiqImage.ps1            # publish, then build this file, then print the digest
#
# Why the context is the publish output and not the repository:
#
#   `src/PIQ.Infrastructure` references the sibling `Edam` checkout (`..\..\..\Edam`), which is outside
#   this repository and 43 997 files / 4.8 GB. A Docker build context cannot reach it, and vendoring it or
#   turning it into a submodule is an external change this wave was not authorized to make (`DEC-121`).
#   The compile therefore stays the repository's documented `dotnet publish` on the host — the same command
#   the gate runs — and this image carries its output only: the API at the root, the Blazor WebAssembly
#   bundle under `wwwroot` (`DEC-124`), and no SDK, no source, no test project, no `.env`.
#
# The tag is pinned to the TFM: the projects target `net10.0` (`Directory.Build.props`) while `global.json`
# pins SDK 11.0.100 (`DEC-077`), so the runtime base is 10.0 and the compile happens with 11.0.100 on the host.

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

# Published-output paths only: the appsettings files carry `${NAME}` placeholders, never a value.
WORKDIR /app
COPY . .

# The official ASP.NET images already listen on 8080 and define APP_UID; both are stated so a reader does
# not have to know the image's defaults, and so a base-image update cannot silently move the port (DEC-121).
ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_NOLOGO=true \
    DOTNET_RUNNING_IN_CONTAINER=true

EXPOSE 8080

# Non-root: the image's own APP_UID (1654), not root and not a user baked into this file.
USER $APP_UID

ENTRYPOINT ["dotnet", "PIQ.WebAPI.dll"]
