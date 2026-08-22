# Dossier de soumission — Autodesk App Store

Ce dossier regroupe tout ce qui peut être préparé à l'avance pour soumettre
**BIMATIKA — Groupe par pièce** sur l'Autodesk App Store. La soumission
finale (formulaire, upload, validation des conditions Autodesk) doit être
faite par toi via ton compte développeur Autodesk — je ne peux pas m'y
connecter à ta place.

> ⚠️ Autodesk fait parfois évoluer les tailles d'image et le formulaire
> exigés. Vérifie les specs exactes sur ton espace développeur au moment de
> soumettre ; ce qui suit reflète les exigences habituelles, à confirmer.

## 1. Informations générales

| Champ | Valeur proposée |
|---|---|
| Nom de l'app | BIMATIKA — Groupe par pièce |
| Éditeur | BIMATIKA (Mohamed Manseur) |
| Catégorie | Architecture / Productivité |
| Plateforme | Autodesk Revit |
| Versions supportées | Revit 2019 – 2024 (build .NET Framework) et Revit 2025+ (build .NET 8) |
| OS | Windows 10 / 11, 64 bits |
| Langue de l'interface | Français |
| Licence | Essai gratuit 30 jours, puis achat unique 10 USD (pas d'abonnement) |
| Site / support | à compléter (ex: bimatika.com) |
| Email de support | à compléter |

## 2. Description courte (≤ ~200 caractères)

> Place automatiquement un groupe de modèle (mobilier, équipements) dans
> toutes les pièces correspondant à un paramètre choisi, orienté selon la
> porte de chaque pièce.

## 3. Description longue

**FR :**

BIMATIKA — Groupe par pièce automatise l'aménagement de vos pièces Revit.

- Choisissez un **groupe de modèle** (mobilier, équipements) déjà présent
  dans votre projet.
- Choisissez un **paramètre de pièce** (Nom, Numéro, ou tout paramètre
  partagé) et une valeur (ex: toutes les pièces nommées « Chambre »).
- BIMATIKA place le groupe dans **toutes les pièces correspondantes en une
  seule action**, et l'oriente automatiquement selon le sens de la porte de
  chaque pièce.
- Fonctionne avec Revit 2019 à 2026+.
- Essai gratuit de 30 jours, puis licence à vie pour 10 USD (aucun
  abonnement, aucune connexion internet requise).

**EN :**

BIMATIKA — Group by Room automates furnishing your Revit rooms.

- Pick a **model group** (furniture, equipment) already present in your
  project.
- Pick a **room parameter** (Name, Number, or any shared parameter) and a
  value (e.g. every room named "Bedroom").
- BIMATIKA places the group in **every matching room in a single action**,
  automatically oriented from each room's door.
- Works with Revit 2019 through 2026+.
- 30-day free trial, then a one-time 10 USD license (no subscription, fully
  offline).

## 4. Icônes / visuels

Fournis dans `icons/` :

- `bimatika-app-icon-400x400.png` — icône carrée grand format (fond navy,
  glyphe crème "B"), même famille visuelle que les icônes ruban.
- `bimatika-app-icon-80x80.png` — icône carrée petit format.
- `bimatika-logo-800x800.png` — logotype BIMATIKA (texte), pour bannières.
- `bimatika-banner-2256x382.png` — bannière large, pour la page produit /
  réseaux sociaux.

**Manquant — à faire toi-même :** des captures d'écran de la fenêtre
"Placer groupe" prise en direct dans Revit (Autodesk demande généralement
plusieurs captures 1920x1080 ou similaires montrant l'app en action). Je ne
peux pas ouvrir Revit pour les générer ; lance le plugin, fais 2-3 captures
représentatives (fenêtre de sélection, résultat dans une pièce, ruban avec
l'icône) et ajoute-les ici dans `screenshots/`.

## 5. Essai / licence — ce que dira l'app

- Les 30 premiers jours après la première utilisation : aucune interruption
  (un rappel discret apparaît à 5 jours de la fin).
- Après 30 jours : une fenêtre d'activation bloque l'usage tant qu'une clé
  valide n'est pas saisie.
- Achat : bouton "Acheter (10$)" ouvre `ActivationForm.PurchaseUrl`
  (`Command.cs`/`ActivationForm.cs` — **à remplacer par ta vraie page de
  vente**, ex. un lien Gumroad/PayPal).
- Après paiement reçu (manuellement, hors plugin), génère la clé du client
  avec `tools/generate-license-key.ps1 -Name "email-du-client"` et
  envoie-la lui par email.

## 6. Checklist avant soumission

- [ ] Remplacer `PurchaseUrl` dans `ActivationForm.cs` par la vraie page de
      vente.
- [ ] Changer `LicenseSecret` dans `LicenseManager.cs` (et le script
      `generate-license-key.ps1` en conséquence) avant la diffusion publique.
- [ ] Construire l'installeur final avec `build_installer.ps1` sur un poste
      qui a Revit 2025/2026 installés (pour inclure le build net8.0-windows).
- [ ] Prendre les captures d'écran réelles dans Revit.
- [ ] Renseigner site/support/email réels ci-dessus.
- [ ] Soumettre via https://apps.autodesk.com (compte développeur requis).
