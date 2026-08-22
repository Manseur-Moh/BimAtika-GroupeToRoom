# BIMATIKA — Groupe par pièce

Plugin Revit qui place automatiquement un **groupe de modèle** (mobilier,
équipements) dans toutes les pièces correspondant à un paramètre choisi
(ex: toutes les pièces nommées « Chambre »), orienté selon la porte de
chaque pièce.

## Compatibilité

- **Revit 2019 – 2024** : build `net48` (.NET Framework 4.8)
- **Revit 2025 et suivants** : build `net8.0-windows` (.NET 8)

Les deux cibles compilent depuis le même code source (`Command.cs`) ; les
rares différences d'API entre générations Revit sont isolées via
compilation conditionnelle (voir `IsModelGroupCategory` dans `Command.cs`).

## Installation (utilisateur final)

1. Télécharger `BimatikaInstaller.exe` (+ dossier `Payload/`) depuis la
   [page des releases](https://github.com/Manseur-Moh/BimAtika-GroupeToRoom/releases).
2. Lancer l'installeur, cocher les versions de Revit à installer, cliquer
   « Installer ».
3. Redémarrer Revit — un onglet **BIMATIKA** apparaît avec le bouton
   « Placer groupe ».

Essai gratuit de **30 jours**, puis licence à vie pour **10 USD** (aucun
abonnement, activation hors-ligne).

## Développement

```bash
# Compiler pour une cible precise
dotnet build MonPlugin.csproj -c Release -f net48
dotnet build MonPlugin.csproj -c Release -f net8.0-windows

# Compiler + deployer directement dans les dossiers Addins locaux (dev)
build.bat

# Construire l'installeur distribuable (dist\BimatikaInstaller.exe + Payload\)
powershell -ExecutionPolicy Bypass -File build_installer.ps1
```

Les chemins des API Revit utilisées pour compiler sont configurables :

```bash
dotnet build MonPlugin.csproj -f net48 -p:RevitApiDirNetFramework="C:\Program Files\Autodesk\Revit 2022"
dotnet build MonPlugin.csproj -f net8.0-windows -p:RevitApiDirNet8="C:\Program Files\Autodesk\Revit 2025"
```

## Licence / essai (pour le mainteneur)

`LicenseManager.cs` gère un essai local de 30 jours (registre HKCU, aucune
connexion internet). Après paiement reçu manuellement (Gumroad/PayPal/...),
génère la clé du client avec :

```powershell
powershell -ExecutionPolicy Bypass -File tools\generate-license-key.ps1 -Name "email-du-client"
```

⚠️ Change `LicenseSecret` dans `LicenseManager.cs` (et la même valeur dans
le script ci-dessus) avant toute diffusion publique, et remplace
`ActivationForm.PurchaseUrl` par ta vraie page de vente.

## Autodesk App Store

Le dossier `app-store/` regroupe les visuels et textes préparés pour une
soumission sur l'Autodesk App Store (voir `app-store/README.md`).
