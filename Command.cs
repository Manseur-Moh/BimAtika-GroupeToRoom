using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Autodesk.Revit.UI;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;
using Autodesk.Revit.Attributes;

// --- Alias : lever les ambiguites entre l'API Revit et Windows Forms / Drawing ---
using Form = System.Windows.Forms.Form;
using ComboBox = System.Windows.Forms.ComboBox;
using Button = System.Windows.Forms.Button;
using Label = System.Windows.Forms.Label;
using Point = System.Drawing.Point;
using Size = System.Drawing.Size;
using TaskDialog = Autodesk.Revit.UI.TaskDialog;

namespace MonPlugin
{
    // =====================================================================
    //  Application : cree l'onglet ruban BIMATIKA et le bouton (avec icone)
    // =====================================================================
    public class BimatikaApp : IExternalApplication
    {
        public Result OnStartup(UIControlledApplication app)
        {
            const string onglet = "BIMATIKA";
            try { app.CreateRibbonTab(onglet); } catch { /* deja cree */ }

            RibbonPanel panel = app.CreateRibbonPanel(onglet, "Groupes");

            string asm = System.Reflection.Assembly.GetExecutingAssembly().Location;
            string dir = System.IO.Path.GetDirectoryName(asm);

            PushButtonData pbd = new PushButtonData(
                "PlacerGroupe", "Placer\ngroupe", asm, "MonPlugin.Commande");
            pbd.ToolTip = "Placer un groupe dans les pieces filtrees, oriente selon la porte.";

            SetImage(pbd, System.IO.Path.Combine(dir, "bimatika32.png"), true);
            SetImage(pbd, System.IO.Path.Combine(dir, "bimatika16.png"), false);

            panel.AddItem(pbd);
            return Result.Succeeded;
        }

        public Result OnShutdown(UIControlledApplication app) { return Result.Succeeded; }

        static void SetImage(PushButtonData pbd, string path, bool grande)
        {
            try
            {
                if (!System.IO.File.Exists(path)) return;
                var img = new System.Windows.Media.Imaging.BitmapImage(new Uri(path));
                if (grande) pbd.LargeImage = img; else pbd.Image = img;
            }
            catch { }
        }
    }

    // =====================================================================
    //  Commande : la logique de placement
    // =====================================================================
    [Transaction(TransactionMode.Manual)]
    public class Commande : IExternalCommand
    {
        // Sens de rotation : -1 = horaire (repere Revit). Passe a +1 si ca tourne a l'envers.
        const double SIGNE = -1.0;
        // Decalage pour caler le "bon sens" (0, 90, 180 ou 270 degres).
        const double OFFSET = 0.0;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            try
            {
                WindowHandle mainWindow = new WindowHandle(commandData.Application.MainWindowHandle);
                if (!CheckLicense(mainWindow))
                    return Result.Cancelled;

                UIDocument uidoc = commandData.Application.ActiveUIDocument;
                if (uidoc == null)
                {
                    TaskDialog.Show("BIMATIKA", "Aucun projet ouvert.");
                    return Result.Cancelled;
                }
                Document doc = uidoc.Document;

                // --- Groupes de modele ---
                List<GroupType> groupTypes = new FilteredElementCollector(doc)
                    .OfClass(typeof(GroupType))
                    .Cast<GroupType>()
                    .Where(gt => IsModelGroupCategory(gt.Category))
                    .OrderBy(gt => gt.Name)
                    .ToList();

                // --- Pieces placees ---
                List<Room> rooms = new FilteredElementCollector(doc)
                    .OfCategory(BuiltInCategory.OST_Rooms)
                    .WhereElementIsNotElementType()
                    .Cast<Room>()
                    .Where(r => r.Area > 0 && r.Location is LocationPoint)
                    .ToList();

                // --- Portes placees : UNE SEULE requete, reutilisee plus bas pour le
                //     filtrage par type choisi (evite une 2e passe FilteredElementCollector
                //     sur potentiellement des centaines/milliers d'instances de portes). ---
                List<FamilyInstance> allDoors = new FilteredElementCollector(doc)
                    .OfClass(typeof(FamilyInstance))
                    .OfCategory(BuiltInCategory.OST_Doors)
                    .Cast<FamilyInstance>()
                    .Where(d => d.Symbol != null)
                    .ToList();

                // --- Types de portes REELLEMENT PLACEES ---
                List<FamilySymbol> doorTypes = allDoors
                    .Select(d => d.Symbol)
                    .GroupBy(s => s.Id)
                    .Select(g => g.First())
                    .OrderBy(s => s.Family.Name).ThenBy(s => s.Name)
                    .ToList();

                if (groupTypes.Count == 0)
                {
                    TaskDialog.Show("BIMATIKA", "Aucun groupe de modele dans le projet.");
                    return Result.Cancelled;
                }
                if (rooms.Count == 0)
                {
                    TaskDialog.Show("BIMATIKA", "Aucune piece placee dans le projet.");
                    return Result.Cancelled;
                }

                // --- Parametres de piece disponibles + parametre "Nom" par defaut ---
                List<RoomParam> roomParams = BuildRoomParams(rooms);
                string paramDefaut = RoomNameLabel(rooms[0]);

                // --- Fenetre ---
                using (PlacementForm form = new PlacementForm(groupTypes, roomParams, rooms, doorTypes, paramDefaut))
                {
                    if (form.ShowDialog(mainWindow) != DialogResult.OK)
                        return Result.Cancelled;

                    GroupType gt = form.SelectedGroupType;
                    RoomParam rp = form.SelectedParam;
                    string valeur = form.SelectedValue;
                    FamilySymbol doorType = form.SelectedDoorType;

                    // Pieces cibles = celles dont le parametre choisi vaut la valeur choisie
                    List<Room> cibles = rooms.Where(r => rp.Get(r) == valeur).ToList();
                    HashSet<ElementId> cibleIds = new HashSet<ElementId>(cibles.Select(r => r.Id));

                    // Portes du type choisi, indexees par piece (FromRoom / ToRoom).
                    // FromRoom/ToRoom peut etre couteux : on ne le calcule QUE pour les
                    // portes du bon type, et on s'arrete des que toutes les pieces cibles
                    // ont trouve leur porte (inutile de continuer a scanner le reste du
                    // batiment une fois le resultat complet).
                    Dictionary<ElementId, FamilyInstance> porteParPiece = new Dictionary<ElementId, FamilyInstance>();
                    if (doorType != null)
                    {
                        foreach (FamilyInstance d in allDoors)
                        {
                            if (porteParPiece.Count >= cibleIds.Count) break;
                            if (d.Symbol.Id != doorType.Id) continue;

                            foreach (Room rm in DoorRooms(d))
                                if (rm != null && cibleIds.Contains(rm.Id) && !porteParPiece.ContainsKey(rm.Id))
                                    porteParPiece[rm.Id] = d;
                        }
                    }

                    int places = 0, sansPorte = 0;

                    using (Transaction t = new Transaction(doc, "Placer groupes par parametre de piece"))
                    {
                        t.Start();

                        // Un groupe fraichement cree n'a pas de geometrie/transform valide
                        // tant que le document n'a pas ete regenere : appeler RotateElement
                        // juste apres chaque PlaceGroup force donc une regeneration COMPLETE
                        // du modele a chaque iteration (tres couteux : O(N) regenerations
                        // pour N pieces). En separant creation et rotation, avec une seule
                        // regeneration entre les deux, on passe a une seule regeneration
                        // pour tout le lot au lieu d'une par piece.
                        List<Room> placeesAvecGroupe = new List<Room>();
                        List<ElementId> groupeIds = new List<ElementId>();

                        foreach (Room room in cibles)
                        {
                            XYZ roomPt = ((LocationPoint)room.Location).Point;
                            Group g = doc.Create.PlaceGroup(roomPt, gt);
                            places++;
                            placeesAvecGroupe.Add(room);
                            groupeIds.Add(g.Id);
                        }

                        doc.Regenerate();

                        for (int i = 0; i < placeesAvecGroupe.Count; i++)
                        {
                            Room room = placeesAvecGroupe[i];
                            FamilyInstance porte;
                            if (porteParPiece.TryGetValue(room.Id, out porte))
                            {
                                double capD = CapPorte(porte.FacingOrientation);
                                double rot = SIGNE * (capD + OFFSET);
                                rot = ((rot % 360.0) + 360.0) % 360.0;

                                if (rot > 0.01 && rot < 359.99)
                                {
                                    XYZ roomPt = ((LocationPoint)room.Location).Point;
                                    Line axe = Line.CreateBound(roomPt,
                                        new XYZ(roomPt.X, roomPt.Y, roomPt.Z + 1.0));
                                    ElementTransformUtils.RotateElement(doc, groupeIds[i], axe, rot * Math.PI / 180.0);
                                }
                            }
                            else
                            {
                                sansPorte++;
                            }
                        }

                        t.Commit();
                    }

                    TaskDialog.Show("BIMATIKA",
                        rp.Name + " = " + valeur + "\n" +
                        "Groupes places : " + places + "\n" +
                        "Pieces sans porte du type choisi : " + sansPorte);
                }

                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return Result.Failed;
            }
        }

        // Verifie l'essai gratuit / la licence. Retourne false si l'utilisateur
        // doit etre bloque (essai expire et pas de cle valide saisie).
        static bool CheckLicense(WindowHandle owner)
        {
            if (LicenseManager.IsLicensed()) return true;

            int joursRestants = LicenseManager.GetTrialDaysLeft();
            if (joursRestants >= 0)
            {
                // Encore en essai : on ne derange l'utilisateur qu'en fin de periode.
                if (joursRestants > 5) return true;

                using (ActivationForm f = new ActivationForm(joursRestants))
                {
                    f.ShowDialog(owner);
                    return true; // essai encore actif quoi qu'il arrive ici
                }
            }

            // Essai termine : blocage tant qu'aucune cle valide n'est saisie.
            using (ActivationForm f = new ActivationForm(joursRestants))
            {
                f.ShowDialog(owner);
                if (!f.WasActivated)
                {
                    TaskDialog.Show("BIMATIKA",
                        "Periode d'essai terminee. Achetez une licence pour continuer a utiliser BIMATIKA.");
                    return false;
                }
                return true;
            }
        }

        // Compare la categorie d'un GroupType a OST_IOSModelGroups.
        // Category.BuiltInCategory n'existe que depuis Revit 2025 (API .NET 8) :
        // on passe donc par Category.Id, dont le type sous-jacent differe aussi
        // (ElementId 32 bits jusqu'a Revit 2024, 64 bits a partir de Revit 2025).
        static bool IsModelGroupCategory(Category cat)
        {
            if (cat == null || cat.Id == null) return false;
#if REVIT_LEGACY_ELEMENTID
            // .IntegerValue est marque obsolete a partir de Revit 2024 (au profit de
            // .Value), mais reste le seul membre present sur toute la plage 2019-2024
            // que cible ce build net48 : on le garde donc volontairement ici.
#pragma warning disable 0618
            return cat.Id.IntegerValue == (int)BuiltInCategory.OST_IOSModelGroups;
#pragma warning restore 0618
#else
            return cat.Id.Value == (long)BuiltInCategory.OST_IOSModelGroups;
#endif
        }

        // Cap de la porte d'apres son SENS (FacingOrientation) : Nord/Haut = 0, sens horaire.
        static double CapPorte(XYZ facing)
        {
            double ang = Math.Atan2(facing.X, facing.Y) * 180.0 / Math.PI;
            if (ang < 0) ang += 360.0;
            return ang;
        }

        static IEnumerable<Room> DoorRooms(FamilyInstance d)
        {
            Room fr = null, tr = null;
            try { fr = d.FromRoom; } catch { }
            try { tr = d.ToRoom; } catch { }
            if (fr != null) yield return fr;
            if (tr != null) yield return tr;
        }

        // Construit la liste des parametres lisibles d'une piece
        static List<RoomParam> BuildRoomParams(List<Room> rooms)
        {
            Room sample = rooms[0];
            List<RoomParam> list = new List<RoomParam>();
            HashSet<string> vus = new HashSet<string>();
            foreach (Parameter p in sample.Parameters)
            {
                if (p == null || p.Definition == null) continue;
                string nom = p.Definition.Name;
                if (string.IsNullOrEmpty(nom) || vus.Contains(nom)) continue;
                vus.Add(nom);
                string capture = nom;
                list.Add(new RoomParam
                {
                    Name = capture,
                    Get = r => ParamToString(r.LookupParameter(capture))
                });
            }
            return list.OrderBy(x => x.Name).ToList();
        }

        // Nom localise du parametre "Nom" de piece (ex. "Nom" en francais)
        static string RoomNameLabel(Room r)
        {
            Parameter p = r.get_Parameter(BuiltInParameter.ROOM_NAME);
            return (p != null && p.Definition != null) ? p.Definition.Name : "Nom";
        }

        // Valeur d'un parametre en texte
        public static string ParamToString(Parameter p)
        {
            if (p == null) return "";
            switch (p.StorageType)
            {
                case StorageType.String:
                    return p.AsString() ?? "";
                case StorageType.Integer:
                    { string v = p.AsValueString(); return !string.IsNullOrEmpty(v) ? v : p.AsInteger().ToString(); }
                case StorageType.Double:
                    { string v = p.AsValueString(); return !string.IsNullOrEmpty(v) ? v : p.AsDouble().ToString(); }
                case StorageType.ElementId:
                    { string v = p.AsValueString(); return !string.IsNullOrEmpty(v) ? v : ""; }
                default:
                    return "";
            }
        }
    }

    // Un parametre de piece : nom affiche + fonction qui lit sa valeur
    public class RoomParam
    {
        public string Name;
        public Func<Room, string> Get;
    }

    // =====================================================================
    //  Fenetre : Groupe / Parametre / Valeur / Type de porte
    // =====================================================================
    public class PlacementForm : Form
    {
        private ComboBox cbGroupe;
        private ComboBox cbParam;
        private ComboBox cbValeur;
        private ComboBox cbPorte;

        public GroupType SelectedGroupType { get; private set; }
        public RoomParam SelectedParam { get; private set; }
        public string SelectedValue { get; private set; }
        public FamilySymbol SelectedDoorType { get; private set; }

        private readonly List<GroupType> _groupes;
        private readonly List<RoomParam> _params;
        private readonly List<Room> _rooms;
        private readonly List<FamilySymbol> _portes;
        private readonly string _paramDefaut;

        public PlacementForm(List<GroupType> groupes, List<RoomParam> parametres,
                             List<Room> rooms, List<FamilySymbol> portes, string paramDefaut)
        {
            _groupes = groupes;
            _params = parametres;
            _rooms = rooms;
            _portes = portes;
            _paramDefaut = paramDefaut;
            BuildUi();
        }

        private void BuildUi()
        {
            this.Text = "BIMATIKA - Placer un groupe";
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.StartPosition = FormStartPosition.CenterParent;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ClientSize = new Size(440, 250);

            AddLabel("Groupe :", 20);
            cbGroupe = AddCombo(17);
            foreach (GroupType gt in _groupes) cbGroupe.Items.Add(gt.Name);
            cbGroupe.SelectedIndex = 0;

            AddLabel("Parametre :", 62);
            cbParam = AddCombo(59);
            foreach (RoomParam rp in _params) cbParam.Items.Add(rp.Name);
            cbParam.SelectedIndexChanged += (s, e) => RefreshValues();

            AddLabel("Valeur :", 104);
            cbValeur = AddCombo(101);

            AddLabel("Type de porte :", 146);
            cbPorte = AddCombo(143);
            foreach (FamilySymbol sy in _portes) cbPorte.Items.Add(sy.Family.Name + " : " + sy.Name);
            cbPorte.SelectedIndex = (_portes.Count > 0) ? 0 : -1;

            // Selection du parametre par defaut ("Nom")
            int idx = _params.FindIndex(p => p.Name == _paramDefaut);
            cbParam.SelectedIndex = (idx >= 0) ? idx : (_params.Count > 0 ? 0 : -1);
            RefreshValues();

            Button btnOk = new Button();
            btnOk.Text = "Placer";
            btnOk.Location = new Point(260, 205);
            btnOk.Width = 80;
            btnOk.Click += OnOk;

            Button btnCancel = new Button();
            btnCancel.Text = "Annuler";
            btnCancel.DialogResult = DialogResult.Cancel;
            btnCancel.Location = new Point(345, 205);
            btnCancel.Width = 80;

            this.Controls.Add(btnOk);
            this.Controls.Add(btnCancel);
            this.AcceptButton = btnOk;
            this.CancelButton = btnCancel;
        }

        private void RefreshValues()
        {
            cbValeur.Items.Clear();
            if (cbParam.SelectedIndex < 0) return;
            RoomParam rp = _params[cbParam.SelectedIndex];
            List<string> vals = _rooms.Select(rp.Get)
                .Where(v => !string.IsNullOrEmpty(v))
                .Distinct()
                .OrderBy(v => v)
                .ToList();
            foreach (string v in vals) cbValeur.Items.Add(v);
            if (cbValeur.Items.Count > 0) cbValeur.SelectedIndex = 0;
        }

        private void AddLabel(string txt, int y)
        {
            Label l = new Label();
            l.Text = txt;
            l.Location = new Point(15, y);
            l.AutoSize = true;
            this.Controls.Add(l);
        }

        private ComboBox AddCombo(int y)
        {
            ComboBox cb = new ComboBox();
            cb.DropDownStyle = ComboBoxStyle.DropDownList;
            cb.Location = new Point(140, y);
            cb.Width = 285;
            this.Controls.Add(cb);
            return cb;
        }

        private void OnOk(object sender, EventArgs e)
        {
            if (cbGroupe.SelectedIndex < 0 || cbParam.SelectedIndex < 0 || cbValeur.SelectedIndex < 0)
                return;
            SelectedGroupType = _groupes[cbGroupe.SelectedIndex];
            SelectedParam = _params[cbParam.SelectedIndex];
            SelectedValue = cbValeur.SelectedItem.ToString();
            SelectedDoorType = (cbPorte.SelectedIndex >= 0) ? _portes[cbPorte.SelectedIndex] : null;
            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }

    // ---- Parente la fenetre a la fenetre principale de Revit ----
    public class WindowHandle : IWin32Window
    {
        private readonly IntPtr _handle;
        public WindowHandle(IntPtr h) { _handle = h; }
        public IntPtr Handle { get { return _handle; } }
    }
}
