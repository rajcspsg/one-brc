
{
  description = "Nix C# .NET console application development environment";

  inputs.nixpkgs.url = "github:NixOS/nixpkgs/nixos-unstable";

  outputs = { self, nixpkgs }:
    let
      systems = [
        "x86_64-linux"
        "aarch64-linux"
      ];

      forAllSystems = nixpkgs.lib.genAttrs systems;
    in
    {
      devShells = forAllSystems (system:
        let
          pkgs = import nixpkgs {
                   inherit system;
                  config.allowUnfree = true;
                  config.permittedInsecurePackages = [
                        "rider-2026.2.4"
                      ];
          };
          dotnetSdk = pkgs.dotnetCorePackages.sdk_11_0;
        in
        {
          default = pkgs.mkShell {
            packages = with pkgs; [
              dotnetSdk
              csharp-ls
              neovim
              git
              ripgrep
              fd
              tree-sitter
              rider
            ];

            DOTNET_ROOT = "${dotnetSdk}/share/dotnet";

            DOTNET_CLI_TELEMETRY_OPTOUT = "1";
            DOTNET_NOLOGO = "1";

            shellHook = ''
              export DOTNET_CLI_HOME="$HOME/.local/share/dotnet"
              export NUGET_PACKAGES="$HOME/.cache/nuget/packages"

              mkdir -p "$DOTNET_CLI_HOME"
              mkdir -p "$NUGET_PACKAGES"

              echo ""
              echo "======================================"
              echo " nix-dotnet-demo-app development shell"
              echo "======================================"
              echo ""
              echo ".NET SDK:"
              dotnet --version
              echo ""
              echo "NuGet cache: $NUGET_PACKAGES"
              echo "C# Language Server:"
              command -v csharp-ls
              echo ""
            '';
          };
        });
    };
}
