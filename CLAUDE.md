\# PROJET : BIMATIKA - Groupe By Room (Aménagements par Groupe)



\## LOGIQUE MÉTIER

1\. L'utilisateur définit des \*\*types d'aménagement\*\* (ex: Chambre, Salon, Cuisine, Bureau)

2\. Il sélectionne des pièces dans le projet Revit

3\. Il assigne un type d'aménagement à un \*\*groupe de pièces\*\*

4\. L'aménagement (mobilier, équipements) est appliqué à \*\*TOUTES\*\* les pièces du groupe en une seule action

5\. Si le nom de la pièce change, l'aménagement suit automatiquement



\## EXEMPLE D'UTILISATION

\- Groupe "Chambre" : Contient les pièces "Chambre 1", "Chambre 2", "Chambre Parentale"

\- Type d'aménagement : "Chambre Standard"

\- Appliquer → Toutes les chambres reçoivent : Lit 160x200, Armoire 3 portes, Bureau



\## STACK TECHNIQUE

\- Langage : C# (.NET Framework 4.8)

\- API : Revit API (Autodesk.Revit.DB)

\- Gestion des paramètres : Paramètres partagés Revit



\## MODÈLES DE DONNÉES



\### RoomGroupModel

```csharp

public class RoomGroupModel

{

&#x20;   public string Id { get; set; }           // Identifiant unique

&#x20;   public string Name { get; set; }         // Nom du groupe (ex: "Chambres")

&#x20;   public FurnitureType Type { get; set; }  // Type d'aménagement

&#x20;   public List<RoomModel> Rooms { get; set; } // Pièces dans le groupe

}

