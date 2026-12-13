using ArchiViewer.Domain.Styling;
using ArchiViewer.ShapeLibrary.Icons;

namespace ArchiViewer.ShapeLibrary.Libraries;

/// <summary>
/// Bibliothèque « Structure de code » : les éléments du langage C#. Chacun crée une note à la manière d’une classe
/// UML : logo du genre à gauche du titre, membres d’exemple dans la zone de texte, couleur propre au genre.
/// </summary>
public sealed class CodeStructureLibrary : IShapeLibrary
{
    public string Id => "structure-de-code";

    public string Name => "Structure de code";

    public int Order => 4;

    public IReadOnlyList<ShapeTemplate> Templates { get; } =
    [
        new NoteTemplate("code.espace-de-noms", "Espace de noms", ShapeIcons.Namespace, ColorEnum.Graphite400,
            "MonApplication.Domaine", "namespace module paquet"),
        new NoteTemplate("code.classe", "Classe", ShapeIcons.Class, ColorEnum.Orange400,
            "+ Nom : string\n+ Executer() : void", "class objet type"),
        new NoteTemplate("code.classe-abstraite", "Classe abstraite", ShapeIcons.AbstractClass, ColorEnum.Terracotta400,
            "+ Executer() : void\n# Valider() : bool «abstract»", "abstract class base héritage"),
        new NoteTemplate("code.interface", "Interface", ShapeIcons.Interface, ColorEnum.Cyan400,
            "+ Executer() : void", "interface contrat abstraction"),
        new NoteTemplate("code.struct", "Struct", ShapeIcons.Struct, ColorEnum.Teal400,
            "+ X : double\n+ Y : double", "structure valeur value type"),
        new NoteTemplate("code.record", "Record", ShapeIcons.Record, ColorEnum.Lime400,
            "+ Id : Guid\n+ Nom : string", "enregistrement données immuable dto"),
        new NoteTemplate("code.enum", "Énumération", ShapeIcons.Enum, ColorEnum.Amber400,
            "Premier\nSecond\nTroisième", "enum valeurs constantes"),
        new NoteTemplate("code.delegue", "Délégué", ShapeIcons.Delegate, ColorEnum.Purple400,
            "(object source, EventArgs e) : void", "delegate fonction rappel callback"),
        new NoteTemplate("code.attribut", "Attribut", ShapeIcons.Attribute, ColorEnum.Graphite400,
            "[AttributeUsage(AttributeTargets.Class)]\n+ Valeur : string", "attribute annotation métadonnées"),
        new NoteTemplate("code.exception", "Exception", ShapeIcons.Exception, ColorEnum.Red400,
            ": Exception\n+ Code : int", "erreur exception throw"),
        new NoteTemplate("code.constructeur", "Constructeur", ShapeIcons.Constructor, ColorEnum.Rose400,
            "+ Classe(string nom)", "constructor new création"),
        new NoteTemplate("code.methode", "Méthode", ShapeIcons.Method, ColorEnum.Lavender400,
            "+ Executer(int nombre) : bool", "method fonction opération"),
        new NoteTemplate("code.propriete", "Propriété", ShapeIcons.Property, ColorEnum.Indigo400,
            "+ Nom : string { get; set; }", "property accesseur get set"),
        new NoteTemplate("code.champ", "Champ", ShapeIcons.Field, ColorEnum.Blue400,
            "- _compteur : int", "field variable membre"),
        new NoteTemplate("code.evenement", "Événement", ShapeIcons.Event, ColorEnum.Yellow400,
            "+ Change : EventHandler", "event signal notification")
    ];
}
