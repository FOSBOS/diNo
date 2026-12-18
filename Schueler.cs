using diNo.diNoDataSetTableAdapters;
using diNo.Properties;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics.Eventing.Reader;
using System.Linq;
using System.Resources;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;

namespace diNo
{
  /// <summary>
  /// Ein Schüler.
  /// </summary>
  public class Schueler : IRepositoryObject
  {
    private diNoDataSet.SchuelerRow data;   // nimmt SchülerRecordset auf
    private Klasse klasse;                  // Objektverweis zur Klasse dieses Schülers
    private List<Kurs> kurse; // Recordset-Menge aller Kurse dieses Schülers
    private SchuelerNoten noten;            // verwaltet alle Noten dieses Schülers
    private IList<Vorkommnis> vorkommnisse; // verwaltet alle Vorkommnisse für diesen Schüler
    private IList<BuchAusleihe> buchausleihen; // verwaltet alle Buchausleihen für diesen Schüler
    private List<diNoDataSet.SchuelerAnschriftRow> anschriften;       // eigene Anschrift + Erziehungsberechtigte
    private List<diNoDataSet.SchuelerWiederholungRow> wiederholungen; // Historie über mehrere Schuljahre
    private diNoDataSet.FpaDataTable fpaDT; // wird zum Speichern benötigt: FPA-Halbjahr 1 und 2
    private diNoDataSet.SeminarfachnoteRow seminar;
    private diNoDataSet.SeminarfachnoteDataTable seminarDT;
    public Zweig Zweig;
    public Punktesumme punktesumme;
    public List<string> absenzen;

    public Schueler(int id)
    {
      this.Id = id;
      this.Refresh();
      punktesumme = new Punktesumme(this);
      absenzen = new List<string>();
    }

    public Schueler(diNoDataSet.SchuelerRow s)
    {
      this.Id = s.Id;
      this.data = s;
      punktesumme = new Punktesumme(this);
      absenzen = new List<string>();
      Zweig = Faecherkanon.GetZweig(data.Ausbildungsrichtung);
    }

    // statische Methode für das Repository
    public static Schueler CreateSchueler(int id)
    {
      return new Schueler(id);
    }

    /// <summary>
    /// Hole alle Daten von Neuem aus der Datenbank.
    /// </summary>
    public void Refresh()
    {
      var rst = new SchuelerTableAdapter().GetDataById(this.Id);
      if (rst.Count == 1)
      {
        this.data = rst[0];
      }
      else
      {
        throw new InvalidOperationException("Konstruktor Schueler: Ungültige ID=" + Id);
      }

      klasse = null;
      kurse = null;
      noten = null;
      vorkommnisse = null;
      buchausleihen = null;
      anschriften = null;
      wiederholungen = null;
      punktesumme = new Punktesumme(this);
      Zweig = Faecherkanon.GetZweig(data.Ausbildungsrichtung);
    }

    /// <summary>
    /// Speichert den Schüler zurück in die DB
    /// </summary>
    public void Save()
    {
      (new SchuelerTableAdapter()).Update(data);
      /* erledigt FPA-Klasse
      if (getKlasse.Jahrgangsstufe == Jahrgangsstufe.Elf && fpaDT != null)
      {
        (new FpaTableAdapter()).Update(fpaDT);
      }*/
      if (getKlasse.Jahrgangsstufe == Jahrgangsstufe.Dreizehn && seminarDT != null)
      {
        (new SeminarfachnoteTableAdapter()).Update(seminarDT);
      }

    }


    /// <summary>
    /// Die Id des Schülers in der Datenbank.
    /// </summary>
    public int Id
    {
      get;
      internal set;
    }

    public int GetId()
    {
      return Id;
    }

    public string Comparer()
    {
      return NameVorname; // wird nicht verwendet (nur fürs Interface)
    }

    public string benutzterVorname
    {
      get { return string.IsNullOrEmpty(data.Rufname) ? data.Vorname : data.Rufname; }
    }

    /// <summary>
    /// Name und Rufname des Schülers, durch ", " getrennt.
    /// </summary>
    public string NameVorname
    {
      get
      {
        return this.Data.Name + ", " + benutzterVorname;
      }
    }

    /// <summary>
    /// ASV-ID (lokales_differenzierungsmerkmal) aus dem ASV-Export
    /// Eindeutig und gleichbleibend für jeden Schüler innerhalb einer ASV-Datenbasis
    /// </summary>
    public string AsvId 
    { 
      get { return Data.Isasv_idNull() ? "" : Data.asv_id; }
    }


    public string VornameName
    {
      get
      {
        return benutzterVorname + " " + Data.Name;
      }
    }
    // Klassenbezeichnung des Schülers, ggf. bei Mischklassen um den Zweig ergänzt.
    public string KlassenBezeichnung
    {
      get
      {
        var k = getKlasse;
        if (k.Zweig == Zweig.None)
          return k.Bezeichnung + ((k.Zweig == Zweig.None && data.Ausbildungsrichtung != "V") ? "_" + data.Ausbildungsrichtung : "");
        else if (k.Bezeichnung.Substring(0, 2) == "FB")
          return k.Bezeichnung + "_" + Data.Schulart;
        else return k.Bezeichnung;
      }
    }

    public string KlasseName
    {
      get
      {
        return getKlasse.Bezeichnung + ", " + Data.Name + ", " + Data.Rufname;
      }
    }


    public string Name
    {
      get
      {
        return this.Data.Name;
      }
    }

    public string Vorname
    {
      get
      {
        return this.Data.Vorname;
      }
    }

    public Schulart Schulart
    {
      get { return Data.Schulart == "B" ? Schulart.BOS : Schulart.FOS; }
    }

    /// <summary>
    /// Ob der Schüler Notenschutz hat
    /// </summary>
    public bool HatNachteilsausgleich
    {
      get { return this.data.LRSStoerung || data.LRSZuschlagMax>0; }      
    }

    public String getNTAText
    {
       get
       {
          return (Data.LRSStoerung ? "Notenschutz" : "")
            + (Data.LRSStoerung && Data.LRSZuschlagMax > 0 ? ", " : "")
            + (Data.LRSZuschlagMax > 0 ? "Zeitzuschlag " + Data.LRSZuschlagMax + "%" : "");
        }
    }
    /// <summary>
    /// Die Klassenbezeichnung 
    /// </summary>
    public Klasse getKlasse
    {
      get
      {
        if (klasse == null)
        {
          klasse = Zugriff.Instance.KlassenRep.Find(data.KlasseId);
        }

        return klasse;
      }
      set
      {
        klasse = value;
        if (klasse.Data.Id != data.KlasseId)
          throw new InvalidOperationException("Klasse passt nicht zur KlassenID des Schülers.");
      }
    }

    public bool hatVorHj
    { get { return (!Data.SonderfallNur2Hj) && (getKlasse.Jahrgangsstufe == Jahrgangsstufe.Zwoelf) && (Data.Schulart == "F"); }
}

public int APFaktor
    { get { return (hatVorHj ? 3 : 2); } }

    /// <summary>
    /// FPA-Noten
    /// </summary>
    public diNoDataSet.FpaDataTable FPANoten
    {
      get
      {
        if (fpaDT == null)
        {
          fpaDT = (new FpaTableAdapter()).GetDataBySchuelerId(Id);
          while (fpaDT.Count < 2) // es werden intern 2 Halbjahre angelegt
          {
            var fpa = fpaDT.NewFpaRow();
            fpa.SchuelerId = Id;
            fpa.Halbjahr = (byte)fpaDT.Count;
            fpaDT.AddFpaRow(fpa);
          }
        }
        return fpaDT;
      }
    }

    public List<FPADruck> FPANotenDruck()
    {
      List<FPADruck> res = new List<FPADruck>();
      if (getKlasse.Jahrgangsstufe == Jahrgangsstufe.Elf)
      {
        res.Add(new FPADruck(FPANoten[0], "1"));
        res.Add(new FPADruck(FPANoten[1], "2"));
      }
      return res;
    }



    public diNoDataSet.SeminarfachnoteRow Seminarfachnote
    {
      get
      {
        if (seminar == null)
        {
          seminarDT = (new SeminarfachnoteTableAdapter()).GetDataBySchuelerId(Id);
          if (seminarDT.Count == 0)
          {
            seminar = seminarDT.NewSeminarfachnoteRow();
            seminar.SchuelerId = Id;
            seminarDT.AddSeminarfachnoteRow(seminar);
          }
          else seminar = seminarDT[0];
        }
        return seminar;
      }
    }

    /// <summary>
    /// Alle Wiederholungen dieses Schülers (Historie über mehrere Schuljahre/Importe hinweg).
    /// </summary>
    public List<diNoDataSet.SchuelerWiederholungRow> getWiederholungenRows()
    {
      if (wiederholungen == null)
      {
        wiederholungen = new List<diNoDataSet.SchuelerWiederholungRow>();
        foreach (var row in new SchuelerWiederholungTableAdapter().GetDataBySchuelerId(this.Id))
          wiederholungen.Add(row);
      }
      return wiederholungen;
    }

    /// <summary>
    /// Fügt eine neue Wiederholung hinzu (z. B. beim ASV-Import erkannt). Bestehende Wiederholungen bleiben als Historie erhalten.
    /// </summary>
    public void AddWiederholung(string schuljahr, string jahrgangsstufe, string grund)
    {
      new SchuelerWiederholungTableAdapter().Insert(this.Id, schuljahr, jahrgangsstufe, grund);
      wiederholungen = null; // damit er die neu lädt
    }

    public bool Wiederholt()
    {
      foreach (var w in getWiederholungenRows())
      {
        if (!w.IsJahrgangsstufeNull() && getKlasse.Jahrgangsstufe == Faecherkanon.GetJahrgangsstufe(w.Jahrgangsstufe))
          return true;
      }
      return false;
    }


    /// <summary>
    /// Liefert entweder
    /// K falls der Schüler in kath. Religionslehre geht
    /// Ev falls evangelisch
    /// Eth falls der Schüler in Ethik geht
    /// Leerstring falls gar keine Zuordnung
    /// </summary>
    public string ReliOderEthik
    {
      get
      {
        return this.Data.IsReligionOderEthikNull() ? "" : this.Data.ReligionOderEthik;
      }

      set
      {
        if (!this.Data.IsReligionOderEthikNull())
          MeldeAb(this.GetFachKuerzel(this.Data.ReligionOderEthik));
        if (!string.IsNullOrEmpty(value))
        {
          MeldeAn(this.GetFachKuerzel(value));
        }

        this.Data.ReligionOderEthik = value;
        Save();
      }
    }

    /// <summary>
    /// vorliegende Methode wird benötigt, weil aus irgendwelchen Gründen z. B. in der Spalte ReliOderEthik "RK" stehen muss
    /// das korrekte Fachkürzel (laut Fächerliste) für kath. Religionslehre einfach "K" lautet
    /// </summary>
    /// <param name="aKuerzel">Ein Fachkürzel aus der Spalte ReliOderEthik</param>
    /// <returns>Ein korrektes Fachkürzel für die Datenbank</returns>
    private string GetFachKuerzel(string aKuerzel)
    {
      switch (aKuerzel)
      {
        case "RK": return "K";
        case "EV": return "Ev";
        case "Eth": return "Eth";
        case "": return "";
        default: throw new InvalidOperationException("ungültiger Wert für ReliOderEthik: " + aKuerzel);
      }
    }

    public DateTime? EintrittAm
    {
      get
      {
        return this.Data.IsEintrittAmNull() ? null : (DateTime?)this.Data.EintrittAm;
      }
    }

    public string EintrittInJahrgangsstufe
    {
      get
      {
        return Data.IsEintrittJahrgangsstufeNull() ? "" : Data.EintrittJahrgangsstufe;
      }
    }

    public string EintrittAusSchulname
    {
      get
      {
        return SchulnummernHolder.GetSchulname(this.Data.EintrittAusSchulnummer);
      }
    }

    /// <summary>
    /// Alle Noten (je Fach/Kurs) dieses Schülers
    /// </summary>
    public SchuelerNoten getNoten
    {
      get
      {
        if (noten == null)
        {
          noten = new SchuelerNoten(this);
        }
        return noten;
      }
    }

    public void ReloadNoten()
    {
      noten = null;
    }

    public List<HjLeistung> Fachreferat
    {
      get { return getNoten.Fachreferat; }
    }

    public Schuelerstatus Status
    {
      get { return (Schuelerstatus)data.Status; }
      set { data.Status = (int)value; }
    }

    /// <summary>
    /// Mahnstufe für offene Bibliotheks-Ausleihen (0=ungemahnt, 1./2. Mahnung, 3=Rechnung).
    /// </summary>
    public Mahnstufe Mahnstufe
    {
      get { return (Mahnstufe)data.Mahnstufe; }
      set { data.Mahnstufe = (byte)value; }
    }

    public string getWiederholungen()
    {
      string result = string.Empty;

      foreach (var w in getWiederholungenRows())
      {
        if (w.IsJahrgangsstufeNull() || !isAWiederholung(w.Jahrgangsstufe)) continue;
        if (result != string.Empty) result += ", ";
        result += w.Jahrgangsstufe + " (" + (w.IsGrundNull() ? "" : w.Grund) + ")";
      }

      return result;
    }

    private bool isAWiederholung(string aWiederholungsEintrag)
    {
      int zahl;
      if (int.TryParse(aWiederholungsEintrag, out zahl))
      {
        return (zahl != 0);
      }

      return false;
    }

    public diNoDataSet.SchuelerRow Data
    {
      get { return this.data; }
    }

    public List<Kurs> Kurse
    {
      get
      {
        if (kurse == null)
        {
          kurse = new List<Kurs>();
          var kursDT = new KursTableAdapter().GetDataBySchulerId(this.Id);
          foreach (var k in kursDT)
            kurse.Add(Zugriff.Instance.KursRep.Find(k.Id));
        }

        return kurse;
      }
    }

    public bool BesuchtKurs(int id)
    {
      foreach (var k in Kurse)
        if (k.Id == id) return true;

      return false;
    }

    public void RemoveVorkommnis(int vorkommnisId)
    {
      (new VorkommnisTableAdapter()).Delete(vorkommnisId);
      this.vorkommnisse = null; // damit er die neu lädt
    }

    public void AddVorkommnis(Vorkommnisart art, string bemerkung, bool DuplikateErlaubt = false)
    {
      DateTime datum = DateTime.Today;
      if (art == Vorkommnisart.MittlereReife) datum = Zugriff.Instance.Zeugnisdatum; // ggf. um andere Zeugnisarten ergänzen
      AddVorkommnis(art, datum, bemerkung, DuplikateErlaubt);
    }

    public void AddVorkommnis(Vorkommnisart art, DateTime datum, string bemerkung, bool DuplikateErlaubt = false)
    {
      if (DuplikateErlaubt || !hatVorkommnis(art))
      {
        new VorkommnisTableAdapter().Insert(datum, bemerkung, this.Id, (int)art);

        if (art == Vorkommnisart.ProbezeitNichtBestanden)
        {
          if ((Zeitpunkt)(Zugriff.Instance.aktZeitpunkt) == Zeitpunkt.HalbjahrUndProbezeitFOS)
          {
            var ta = new VorkommnisTableAdapter();
            ta.DeleteForPZBySchuelerId(Id); // löscht Zwischenzeugnis und Gefährdungsmitteilungen
            ta.UpdateGefahrAbweisung(Id); // wird "darf nicht mehr wiederholen"
          }
          if (MessageBox.Show("Soll der Schüler aus allen Kursen abgemeldet werden?", "diNo", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            Austritt(Data.ProbezeitBis);
        }


        this.vorkommnisse = null; // damit er die neu lädt
      }
    }

    public IList<Vorkommnis> Vorkommnisse
    {
      get
      {
        if (this.vorkommnisse == null)
        {
          this.vorkommnisse = new List<Vorkommnis>();
          foreach (var vorkommnis in new VorkommnisTableAdapter().GetDataBySchuelerId(this.Id))
          {
            this.vorkommnisse.Add(new Vorkommnis(vorkommnis));
          }
        }

        return this.vorkommnisse;
      }
    }

    // gibt an, ob der Schüler das übergebene Vorkommnis bereits gespeichert hat (z.B. um Duplikate zu vermeiden)
    public bool hatVorkommnis(Vorkommnisart art)
    {
      foreach (var v in Vorkommnisse)
      {
        if (v.Art == art) return true;
      }
      return false;
    }

    public Vorkommnis getVorkommnis(Vorkommnisart art){
      foreach (var v in Vorkommnisse)
      {
        if (v.Art == art) return v;
      }
      return null;
    }

    /// <summary>
    /// Alle Buchausleihen dieses Schülers (aktive und bereits zurückgegebene).
    /// </summary>
    public IList<BuchAusleihe> Buchausleihen
    {
      get
      {
        if (this.buchausleihen == null)
        {
          this.buchausleihen = new List<BuchAusleihe>();
          foreach (var row in new SchuelerBuecherTableAdapter().GetDataBySchuelerId(this.Id))
            this.buchausleihen.Add(new BuchAusleihe(row));
        }
        return this.buchausleihen;
      }
    }

    /// <summary>
    /// Nur die noch nicht zurückgegebenen Ausleihen.
    /// </summary>
    public IEnumerable<BuchAusleihe> AktiveAusleihen => Buchausleihen.Where(a => a.IstAktiv);

    /// <summary>
    /// Ob der Schüler dieses Buch aktuell aktiv (noch nicht zurückgegeben) ausgeliehen hat.
    /// </summary>
    public bool HatAktiveAusleihe(int buchId) => AktiveAusleihen.Any(a => a.BuchId == buchId);

    /// <summary>
    /// Bucht ein Buch für diesen Schüler ein (manuelle oder Standardsatz-Einbuchung).
    /// </summary>
    public void Ausleihen(Buch buch, DateTime? datum = null)
    {
      new SchuelerBuecherTableAdapter().Insert(this.Id, buch.Id, datum ?? DateTime.Today);
      this.buchausleihen = null; // damit er die neu lädt
    }

    /// <summary>
    /// Gibt eine einzelne Ausleihe zurück.
    /// </summary>
    public void BuchZurueckgeben(int ausleiheId, DateTime? datum = null)
    {
      var ausleihe = Buchausleihen.FirstOrDefault(a => a.Id == ausleiheId);
      if (ausleihe == null) return;
      ausleihe.Zurueckgeben(datum);
      this.buchausleihen = null; // damit er die neu lädt
    }

    /// <summary>
    /// Macht die Rückgabe einer einzelnen Ausleihe rückgängig.
    /// </summary>
    public void BuchZurueckgebenRueckgaengig(int ausleiheId)
    {
      var ausleihe = Buchausleihen.FirstOrDefault(a => a.Id == ausleiheId);
      if (ausleihe == null) return;
      ausleihe.RueckgabeRueckgaengig();
      this.buchausleihen = null; // damit er die neu lädt
    }

    /// <summary>
    /// Rückgabefunktion: gibt alle noch aktiven Ausleihen dieses Schülers zurück (z.B. beim Austritt).
    /// </summary>
    public void AlleBuecherZurueckgeben(DateTime? datum = null)
    {
      foreach (var ausleihe in AktiveAusleihen.ToList())
        ausleihe.Zurueckgeben(datum);
      this.buchausleihen = null; // damit er die neu lädt
    }

    /// <summary>
    /// Bucht die zur Jahrgangsstufe/Schulart/Zweig dieses Schülers passenden Standardbücher ein.
    /// Bereits aktiv ausgeliehene Bücher werden dabei übersprungen (keine Duplikate).
    /// Liefert die Liste der tatsächlich neu eingebuchten Standardsätze.
    /// </summary>
    public List<BuchStandardsatz> EinbuchenStandardsatz(DateTime? datum = null)
    {
      var passende = BuchStandardsaetze.Instance.GetFuer(this);
      var neu = new List<BuchStandardsatz>();
      foreach (var satz in passende)
      {
        if (HatAktiveAusleihe(satz.BuchId)) continue;
        Ausleihen(satz.Buch, datum);
        neu.Add(satz);
      }
      return neu;
    }

    // nur für 13. Klasse: hat erfolgreich die 2. FS besucht
    public bool HatZweiteFremdsprache()
    {
      foreach (var f in getNoten.alleSprachen)
      {
        if (f.getFach.getKursniveau() == Kursniveau.Englisch) continue;
        if (Fremdsprachen.HjToSprachniveau(f) >= Sprachniveau.B1) return true;
      }

      return false;
    }

    public Vorkommnisart Zeugnisart(Zeitpunkt zeitpunkt)
    {
      if (zeitpunkt == Zeitpunkt.HalbjahrUndProbezeitFOS)
        return Vorkommnisart.Zwischenzeugnis;

      else if (zeitpunkt == Zeitpunkt.DrittePA && getKlasse.Jahrgangsstufe >= Jahrgangsstufe.Zwoelf)
      {
        if (getNoten.HatNichtBestanden() || hatVorkommnis(Vorkommnisart.PruefungNichtBestanden))
          return Vorkommnisart.Jahreszeugnis;
        else if (getKlasse.Jahrgangsstufe == Jahrgangsstufe.Zwoelf)
          return Vorkommnisart.Fachabiturzeugnis;
        else if (getKlasse.Jahrgangsstufe == Jahrgangsstufe.Dreizehn)
          return (HatZweiteFremdsprache() ? Vorkommnisart.allgemeineHochschulreife : Vorkommnisart.fachgebundeneHochschulreife);
      }
      else if (zeitpunkt == Zeitpunkt.Jahresende && getKlasse.Jahrgangsstufe < Jahrgangsstufe.Zwoelf)
        return Vorkommnisart.Jahreszeugnis;

      return Vorkommnisart.NotSet;
    }



    /// <summary>
    /// Methode für den Klassenwechsel ohne Notenmitnahme.
    /// </summary>
    /// <param name="nachKlasse"></param>
    public void WechsleKlasse(Klasse nachKlasse)
    {
      // melde den Schüler aus allen Kursen ab.
      foreach (var kurs in this.Kurse)
      {
        MeldeAb(kurs);
      }

      data.KlasseId = nachKlasse.Data.Id;
      getKlasse = nachKlasse;
      Save();

      var kurse = AlleNotwendigenKurse();
      foreach (var kurs in kurse)
      {
        MeldeAn(kurs);
      }

      this.Refresh();
    }

    /// <summary>
    /// Austritt eines Schülers. Das Feld Austrittsdatum wird gesetzt und der Schüler aus allen Kursen abgemeldet.
    /// </summary>
    /// <param name="when">Wann der Schüler ausgetreten ist.</param>
    public void Austritt(DateTime when)
    {
      Status = Schuelerstatus.Abgemeldet;
      data.Austrittsdatum = when;
      Save();
      //if (Wiederholt())  
      //  AddVorkommnis(Vorkommnisart.DarfNichtMehrWiederholen, ""); // wird aus Gefahr der Abweisung generiert.
    }

    /// <summary>
    /// Wechselt einen Schüler aus einem Kurs in einen anderen.
    /// Konkret: Aus dem Von-Kurs-Fachkürzel wird er rausgeworfen und im Nach-Kurs-Fachkürzel angemeldet.
    /// meist: K für katholisch, Ev für Evangelisch, Eth für Ethik, F für Französisch, F-Wi für Französisch (fortgeführt)
    /// </summary>
    /// <param name="von"></param>
    /// <param name="nach">K für katholisch, Ev für Evangelisch, Eth für Ethik</param>
    public void WechsleKurse(string von, string nach)
    {
      MeldeAb(von);
      MeldeAn(nach);
    }

    public void MeldeAb(string vonFachKuerzel)
    {
      foreach (var kurs in this.Kurse)
      {
        if (kurs.getFach.Kuerzel == vonFachKuerzel)
        {
          MeldeAb(kurs);
        }
      }
    }

    public void MeldeAb(Kurs vonKurs)
    {
      new SchuelerKursTableAdapter().Delete(this.Id, vonKurs.Id);
      this.Refresh();
    }

    public void MeldeAn(Kurs beiKurs)
    {
      SchuelerKursTableAdapter skAda = new SchuelerKursTableAdapter();
      if (skAda.GetCountBySchuelerAndKurs(this.Id, beiKurs.Id) == 0)
      {
        new SchuelerKursTableAdapter().Insert(this.Id, beiKurs.Id);
        this.Refresh();
      }
    }

    public void MeldeAn(string nachFachKuerzel)
    {
      FachTableAdapter ada = new FachTableAdapter();
      foreach (var kurs in AlleMoeglichenKurse())
      {
        var fach = kurs.getFach;
        if (fach.Kuerzel == nachFachKuerzel)
        {
          MeldeAn(kurs);
        }
      }
    }

    // prüft, ob der übergebene Kurs ein potenzielle Kandidat für diesen Schüler ist
    // berücksichtigt dabei den gewählten Zweig bei Mischklassen
    public bool KursPasstZumZweig(Kurs k)
    {
      string kuerzel = k.getFach.Kuerzel;
      if (k.Data.IsZweigNull()) return true;
      if (k.Data.Zweig == "F" || k.Data.Zweig == "B") // Zweckentfremdung für BOS oder FOS-Kurs bei FB-Mischklassen
      {
        if (Data.IsSchulartNull()) return true;
        return k.Data.Zweig == Data.Schulart;
      }
      else
      {
        return k.Data.Zweig.Contains(Data.Ausbildungsrichtung);
      }
    }

    // prüft, ob der übergebene Kurs ein potenzielle Kandidat für diesen Schüler ist
    // berücksichtigt dabei den gewählten Zweig bei Mischklassen, Reliunterricht, Französisch
    // eignet sich für die Vorbelegung von Kursen beim Schülerimport
    public bool KursPasstZumSchueler(Kurs k)
    {
      bool result = this.KursPasstOhneGeschlechtspruefung(k);
      if (result)
      {
        // entweder ist der Kurs für alle Geschlechter oder das Geschlecht passt
        return k.Geschlecht == null || k.Geschlecht == this.Data.Geschlecht;
      }
      else
      {
        return false;
      }
    }

    private bool KursPasstOhneGeschlechtspruefung(Kurs k)
    {
      string kuerzel = k.getFach.Kuerzel;
      string reli = getReliKuerzel();
      
      if (kuerzel == "K" || kuerzel == "Ev" || kuerzel == "Eth") return (kuerzel == reli);
      /* obsolet mit WPF
      else if (kuerzel == "F") return !Data.IsFremdsprache2Null() && (kuerzel == Data.Fremdsprache2);
      else if (kuerzel == "F-Wi" && Data.Wahlpflichtfach == "F-Wi") return true;
      // die Wirtschaftler gehen in Wirtschaftsinformatik, sofern sie nicht franz. fortgeführt als wahlpflichtfach haben
      else if (kuerzel == "WIn" && Zweig == Zweig.Wirtschaft && (Data.IsWahlpflichtfachNull() || Data.Wahlpflichtfach != "F-Wi")) return true; // Standardfall (oft unbelegt)
      // alle anderen Zweige müssen den Franz. oder WInf Kurs schon wählen, damit sie reingehen
      else if (kuerzel == "F-Wi" || kuerzel == "WIn") return (kuerzel == Data.Wahlpflichtfach);
      */
      else return KursPasstZumZweig(k);
    }


    // wandelt das beim Schüler gespeicherte Bekenntnis in das Fachkürzel um
    public string getReliKuerzel()
    {
      // manche belegen einen anderen Reliunterricht als das zugehörige Bekenntnis:
      string unt = Data.IsReligionOderEthikNull() ? Data.Bekenntnis : Data.ReligionOderEthik;

      if (unt == "RK") return "K";
      else if (unt == "EV") return "Ev";
      else return "Eth";
    }

    public IList<Kurs> AlleMoeglichenKurse()
    {
      var result = new List<Kurs>();
      foreach (Kurs k in getKlasse.Kurse)
        if (KursPasstZumZweig(k))
          result.Add(k);

      return result;
    }

    // liefert alle Kurse, die der Schüler besuchen sollte (je nach Einstellungen in seinen Wahlpflichtfächern)    
    public IList<Kurs> AlleNotwendigenKurse()
    {
      var result = new List<Kurs>();
      foreach (Kurs k in getKlasse.Kurse)
        if (KursPasstZumSchueler(k) && k.getFach.Typ != FachTyp.WPF)
          result.Add(k);

      return result;
    }

    // wenn dem Schüler ein neuer Kurs hinzugefügt wird, z.B. kath. Religion, dann wird automatisch das
    // Feld ReligionOderEthik angepasst
    public void PasseWahlfachschluesselAn(Kurs k)
    {
      string kuerzel = k.getFach.Kuerzel;
      if (kuerzel == "K") Data.ReligionOderEthik = "RK";
      else if (kuerzel == "Ev") Data.ReligionOderEthik = "EV";
      else if (kuerzel == "Eth") Data.ReligionOderEthik = "Eth";
    }


    // Liefert den Zeitpunkt des PZ-Endes (bezogen auf das laufende Schuljahr)
    public Zeitpunkt HatProbezeitBis()
    {
      if (getKlasse.Jahrgangsstufe == Jahrgangsstufe.Elf)
      {
        ;
      }
      if (!data.IsProbezeitBisNull())
      {
        // PZ im Dezember = BOS
        if (data.ProbezeitBis > DateTime.Parse("1.12." + Zugriff.Instance.Schuljahr)
            && data.ProbezeitBis < DateTime.Parse("20.12." + Zugriff.Instance.Schuljahr))
          return Zeitpunkt.ProbezeitBOS;

        // PZ im Februar = FOS
        if (data.ProbezeitBis > DateTime.Parse("1.2." + (Zugriff.Instance.Schuljahr + 1))
            && data.ProbezeitBis < DateTime.Parse("1.3." + (Zugriff.Instance.Schuljahr + 1)))
          return Zeitpunkt.HalbjahrUndProbezeitFOS;
      }
      return Zeitpunkt.None;
    }

    // keine Änderung mit Fachreferat
    public int GetAnzahlEinbringung()
    {
      if (getKlasse.Jahrgangsstufe == Jahrgangsstufe.Dreizehn)
      {
        return 16;
      }

      if (!hatVorHj)
      {
        return 17;
      }

      return 25;
    }

    public ZweiteFSArt getZweiteFSArt()
    {
      return (ZweiteFSArt)(getNoten.ZweiteFSalt != null ? 2 : Data.AndereFremdspr2Art);
    }

    public int Alter()
    {
      return Alter(DateTime.Now);
    }

    public int Alter(DateTime datum)
    {
      int jahre = datum.Year - data.Geburtsdatum.Year;
      var dieserGebTag = data.Geburtsdatum.AddYears(jahre);
      if (datum.CompareTo(dieserGebTag) < 0) { jahre--; }
      return jahre;
    }

    public string getErSie(bool Satzanfang = false)
    {
      if (Data.Geschlecht == "D") return data.Vorname + " " + data.Name;
      if (Satzanfang) return (Data.Geschlecht == "M" ? "Er" : "Sie");
      else return (Data.Geschlecht == "M" ? "er" : "sie");
    }
    public string getIhmIhr()
    {
      switch (Data.Geschlecht)
      {
        case "M": return "ihm";
        case "W": return "ihr";
        default: return data.Vorname + " " + data.Name;
      }
    }

    public string getHerrFrau()
    {
      switch (Data.Geschlecht)
      {
        case "M": return "Herr ";
        case "W": return "Frau ";
        default: return "";
      }
    }

    public string getDerSchueler()
    {
      switch (Data.Geschlecht)
      {
        case "M": return "Der Schüler";
        case "W": return "Die Schülerin";
        default: return data.Vorname + " " + data.Name;
      }
    }

    public string getIhrSohn(int fall=1)
    {
      switch (Data.Geschlecht)
      {
        case "M": return (fall==2) ? "Ihres Sohnes" : ((fall==3) ? "Ihrem Sohn" : "Ihr Sohn");
        case "W": return (fall==1) ? "Ihre Tochter" : "Ihrer Tochter";
        default: return "";
      }
    }

    public string getHerrnFrau()
    {
      return getHerrnFrau(Data.Geschlecht);
    }

    private string getHerrnFrau(string k)
    {
      switch (k)
      {
        case "M":
        case "H": return "Herrn ";
        case "W":
        case "F": return "Frau ";
        case "U": return "Herrn und Frau ";
        default: return "";
      }
    }

    private string erzAnr(string anrede, string nachname)
    {
      if (anrede == "M" || anrede == "H")
        return "Sehr geehrter Herr " + nachname + ",<br>";
      else
        return "Sehr geehrte Frau " + nachname + ",<br>";
    }

    /// <summary>
    /// Alle Anschriften dieses Schülers: seine eigene (AnschriftWessen="3") sowie die der Erziehungsberechtigten (1/2) und ggf. weitere (4).
    /// </summary>
    public List<diNoDataSet.SchuelerAnschriftRow> getAnschriftenRows()
    {
      if (anschriften == null)
      {
        anschriften = new List<diNoDataSet.SchuelerAnschriftRow>();
        foreach (var row in new SchuelerAnschriftTableAdapter().GetDataBySchuelerId(this.Id))
          anschriften.Add(row);
      }
      return anschriften;
    }

    /// <summary>
    /// Fügt eine Anschrift hinzu (eigene oder eines Erziehungsberechtigten), z. B. beim ASV-Import.
    /// </summary>
    public void AddAnschrift(string anschriftWessen, string anschriftstyp, string nachnamePerson, string vornamePerson, string anredePerson, string verwandtschaftsbezeichnung,
      string strasse, string hausnummer, string plz, string ort, string telefonnummer, string mobilnummer, string email, bool? hauptAnsprechpartner, bool? auskunftsberechtigt)
    {
      var spalten = new diNoDataSet.SchuelerAnschriftDataTable().Columns;
      PruefeMaxLaenge(spalten, "AnschriftWessen", anschriftWessen);
      PruefeMaxLaenge(spalten, "Anschriftstyp", anschriftstyp);
      PruefeMaxLaenge(spalten, "NachnamePerson", nachnamePerson);
      PruefeMaxLaenge(spalten, "VornamePerson", vornamePerson);
      PruefeMaxLaenge(spalten, "AnredePerson", anredePerson);
      PruefeMaxLaenge(spalten, "Verwandtschaftsbezeichnung", verwandtschaftsbezeichnung);
      PruefeMaxLaenge(spalten, "Strasse", strasse);
      PruefeMaxLaenge(spalten, "Hausnummer", hausnummer);
      PruefeMaxLaenge(spalten, "PLZ", plz);
      PruefeMaxLaenge(spalten, "Ort", ort);
      PruefeMaxLaenge(spalten, "Telefonnummer", telefonnummer);
      PruefeMaxLaenge(spalten, "Mobilnummer", mobilnummer);
      PruefeMaxLaenge(spalten, "Email", email);

      new SchuelerAnschriftTableAdapter().Insert(this.Id, anschriftWessen, anschriftstyp, nachnamePerson, vornamePerson, anredePerson, verwandtschaftsbezeichnung,
        strasse, hausnummer, plz, ort, telefonnummer, mobilnummer, email, hauptAnsprechpartner, auskunftsberechtigt);
      anschriften = null; // damit er die neu lädt
    }

    /// <summary>
    /// Prüft einen Wert gegen die in der DataTable hinterlegte Spaltenlänge und wirft bei Überschreitung
    /// eine aussagekräftige Fehlermeldung (Feldname, Wert, erlaubte Länge), statt die kryptische
    /// SqlException "Zeichenfolgen- oder Binärdaten würden abgeschnitten" bis zum Aufrufer durchzulassen.
    /// </summary>
    private static void PruefeMaxLaenge(DataColumnCollection spalten, string spaltenname, string wert)
    {
      if (string.IsNullOrEmpty(wert)) return;
      int maxLaenge = spalten[spaltenname].MaxLength;
      if (maxLaenge >= 0 && wert.Length > maxLaenge)
        throw new ArgumentException($"Feld '{spaltenname}' ist zu lang ({wert.Length} von max. {maxLaenge} Zeichen): \"{wert}\"");
    }

    public diNoDataSet.SchuelerAnschriftRow getEigeneAnschrift()
    {
      foreach (var a in getAnschriftenRows())
        if (a.AnschriftWessen == "3") return a;
      return null;
    }

    // AnschriftWessen: "1"=Erziehungsberechtigte/r, "2"=weitere/r Erziehungsberechtigte/r
    // Iteriert über alle Erziehungsberechtigten, unabhängig von deren Anzahl
    public IEnumerable<diNoDataSet.SchuelerAnschriftRow> getErziehungsberechtigte()
    {
      foreach (var a in getAnschriftenRows())
        if (a.AnschriftWessen == "1" || a.AnschriftWessen == "2")
          yield return a;
    }

  
    /// <summary>
    /// Legt die eigene Anschrift (AnschriftWessen="3") an oder aktualisiert sie, z. B. aus der Stammdaten-Ansicht.
    /// </summary>
    public void SaveEigeneAnschrift(string strasse, string hausnummer, string plz, string ort, string telefonnummer, string email)
    {
      var eigene = getEigeneAnschrift();
      if (eigene == null)
      {
        AddAnschrift("3", null, null, null, null, null, strasse, hausnummer, plz, ort, telefonnummer, null, email, null, null);
      }
      else
      {
        eigene.Strasse = strasse;
        eigene.Hausnummer = hausnummer;
        eigene.PLZ = plz;
        eigene.Ort = ort;
        eigene.Telefonnummer = telefonnummer;
        eigene.Email = email;
        new SchuelerAnschriftTableAdapter().Update(eigene);
      }
    }

    /// <summary>
    /// Legt einen Erziehungsberechtigten (AnschriftWessen="1" bzw. "2") an, aktualisiert ihn oder löscht ihn wieder,
    /// je nachdem ob Angaben vorhanden sind, z. B. aus der Sekretariats-Ansicht.
    /// </summary>
    public void SaveErziehungsberechtigter(string anschriftWessen, string vorname, string nachname, string telefonnummer, string email, bool hauptAnsprechpartner)
    {
      var row = getAnschriftenRows().FirstOrDefault(a => a.AnschriftWessen == anschriftWessen);
      bool istLeer = string.IsNullOrWhiteSpace(vorname) && string.IsNullOrWhiteSpace(nachname) && string.IsNullOrWhiteSpace(telefonnummer) && string.IsNullOrWhiteSpace(email);

      if (row == null)
      {
        if (istLeer) return;
        AddAnschrift(anschriftWessen, null, nachname, vorname, null, null, null, null, null, null, telefonnummer, null, email, hauptAnsprechpartner, null);
      }
      else if (istLeer)
      {
        new SchuelerAnschriftTableAdapter().Delete(row.Id);
        anschriften = null;
      }
      else
      {
        row.VornamePerson = vorname;
        row.NachnamePerson = nachname;
        row.Telefonnummer = telefonnummer;
        row.Email = email;
        row.HauptAnsprechpartner = hauptAnsprechpartner;
        new SchuelerAnschriftTableAdapter().Update(row);
      }
    }

    /// <summary>
    /// Liefert die Mailadresse des als Hauptansprechpartner markierten Elternteils.
    /// Ist keiner als Hauptansprechpartner markiert, wird die Mailadresse desjenigen
    /// Elternteils geliefert, der eine Mailadresse gespeichert hat.
    /// </summary>
    public string GetElternMail()
    {
      foreach (var eltern in getErziehungsberechtigte())
      {
        if (!eltern.IsHauptAnsprechpartnerNull() && eltern.HauptAnsprechpartner
          && !eltern.IsEmailNull() && eltern.Email != "")
          return eltern.Email;
      }
      foreach (var eltern in getErziehungsberechtigte())
      {
        if (!eltern.IsEmailNull() && eltern.Email != "")
          return eltern.Email;
      }
      return "";
    }

    /// <summary>
    /// Liefert die private Mailadresse des Schülers (aus der eigenen Anschrift, nicht die
    /// schulische MailSchule). Wird z.B. für Mahnung/Rechnung-Mails aus der Bibliothek genutzt.
    /// </summary>
    public string GetPrivatMail()
    {
      var eigene = getEigeneAnschrift();
      return eigene == null || eigene.IsEmailNull() ? "" : eigene.Email;
    }

    public string ErzeugeAnrede(bool ElternadresseVerwenden, bool Duzen=false)
    {
      if (ElternadresseVerwenden)
      {
        string s = "";
        foreach (var eltern in getErziehungsberechtigte())
          if (!eltern.IsAnredePersonNull() && eltern.AnredePerson != "") s += erzAnr(eltern.AnredePerson, eltern.NachnamePerson);
        s += "<br>";
        return s;
      }
      else if (Duzen)
        return "Hallo " + Data.Rufname + ",<br>";
      else
      {
        return erzAnr(Data.Geschlecht, Data.Name) + "<br>";
      }
    }

    // Adresse von Minderjährigen mit den Eltern
    public string ErzeugeAdresse(bool ElternadresseVerwenden)
    {
      string s = "";
      if (ElternadresseVerwenden)
      {
        var elternListe = new List<diNoDataSet.SchuelerAnschriftRow>();
        foreach (var eltern in getErziehungsberechtigte())
          elternListe.Add(eltern);

        if (elternListe.Count >= 2)
        {
          // bei mehreren Eltern steht die Anrede in derselben Zeile wie der Name:
          foreach (var eltern in elternListe)
          {
            string anrede = !eltern.IsAnredePersonNull() ? eltern.AnredePerson : "";
            s += getHerrnFrau(anrede) + eltern.VornamePerson + " " + eltern.NachnamePerson + "\n";
          }
        }
        else if (elternListe.Count == 1)
        {
          // bei nur einem Elternteil bekommt die Anrede eine eigene Zeile:
          var eltern = elternListe[0];
          string anrede = !eltern.IsAnredePersonNull() ? eltern.AnredePerson : "";
          s = getHerrnFrau(anrede) + "\n" + eltern.VornamePerson + " " + eltern.NachnamePerson + "\n";
        }
      }
      else
        s = getHerrnFrau(Data.Geschlecht) + "\n" + VornameName + "\n";

      var eigeneAnschrift = getEigeneAnschrift();
      if (eigeneAnschrift != null)
      {
        s += eigeneAnschrift.Strasse + (eigeneAnschrift.IsHausnummerNull() || eigeneAnschrift.Hausnummer == "" ? "" : " " + eigeneAnschrift.Hausnummer) + "\n";
        s += eigeneAnschrift.PLZ + " " + eigeneAnschrift.Ort;
      }
      return s;
    }

    public string getLoginname()
    {
      if (Data.IsMailSchuleNull())
        return "";
      string s = Data.MailSchule;
      int i = s.IndexOf("@");
      if (i < 1) return s;
      return s.Substring(0,i);      
    }    
  }

  public static class SchulnummernHolder
  {
    private static Dictionary<int, string> schulenInBayern = ReadFromResource();

    private static Dictionary<int, string> ReadFromResource()
    {
      Dictionary<int, string> result = new Dictionary<int, string>();
      foreach (string line in Resources.ListeAllerSchulenInBayern.Split('\n'))
      {
        string[] array = line.Split(';');
        int schulnummer = int.Parse(array[0]);
        string name = array[2].Trim();

        if (!result.ContainsKey(schulnummer))
        {
          result.Add(schulnummer, name);
        }
      }

      return result;
    }

    public static string GetSchulname(int schulnummer)
    {      
      bool b = schulenInBayern.ContainsKey(schulnummer);
      return b ? schulenInBayern[schulnummer] : "";      
    }
  }

  public enum Schuelerstatus
  {
    Aktiv = 0,
    Abgemeldet = 1
  }

  public enum Mahnstufe : byte
  {
    Ungemahnt = 0,
    ErsteMahnung = 1,
    ZweiteMahnung = 2,
    Rechnung = 3
  }

}