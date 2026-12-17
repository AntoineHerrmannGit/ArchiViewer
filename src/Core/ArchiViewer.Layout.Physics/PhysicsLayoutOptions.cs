namespace ArchiViewer.Layout.Physics;

/// <summary>
/// Réglages du moteur physique. Les distances sont en pixels du canevas.
/// Les valeurs par défaut ont été choisies pour des diagrammes de quelques dizaines de formes ;
/// elles sont regroupées ici pour pouvoir être ajustées (et testées) sans toucher aux algorithmes.
/// </summary>
public sealed record PhysicsLayoutOptions
{
    // ----- Distances -----

    /// <summary>Écart minimal souhaité entre les bords de deux formes : en dessous, elles se repoussent fortement.</summary>
    public double Margin { get; init; } = 50;

    /// <summary>Écart toléré entre deux formes à la fin (suppression des chevauchements).</summary>
    public double MinimumGap { get; init; } = 16;

    /// <summary>
    /// Écart minimal entre le cadre du libellé d’un lien et une forme : en dessous, c’est un chevauchement,
    /// faute prioritaire au même titre que deux formes qui se recouvrent.
    /// </summary>
    public double LabelClearance { get; init; } = 4;

    /// <summary>
    /// Écart souhaité entre un lien et une forme qui n’est pas l’une de ses extrémités : un lien plus proche frôle le
    /// contour. Ce défaut est corrigé à la fin (<see cref="MaximumClearanceEvaluations"/>), sans jamais ajouter de
    /// chevauchement, de lien sous une forme ni de croisement.
    /// </summary>
    public double EdgeShapeClearance { get; init; } = 12;

    /// <summary>Longueur « au repos » d’un lien, de bord à bord : distance d’équilibre de deux formes reliées.</summary>
    public double LinkRestLength { get; init; } = 160;

    /// <summary>Portée de la répulsion faible entre formes non reliées (au-delà, aucune force).</summary>
    public double RepulsionRange { get; init; } = 300;

    /// <summary>Écart minimal souhaité entre deux formes de groupes différents (les groupes restent distincts).</summary>
    public double GroupSeparation { get; init; } = 90;

    // ----- Raideurs des forces (fraction de l’écart corrigée à chaque itération) -----

    /// <summary>Répulsion de contact, façon Van der Waals : très forte sous <see cref="Margin"/>.</summary>
    public double ContactStiffness { get; init; } = 0.5;

    /// <summary>Ressort des liens : attire au-delà de la longueur de repos, repousse en deçà.</summary>
    public double LinkStiffness { get; init; } = 0.06;

    /// <summary>Répulsion faible entre formes non reliées, décroissante jusqu’à <see cref="RepulsionRange"/>.</summary>
    public double RepulsionStrength { get; init; } = 6;

    /// <summary>Cohésion d’un groupe : attraction de chaque membre vers le centre du groupe.</summary>
    public double GroupStiffness { get; init; } = 0.05;

    /// <summary>Répulsion entre formes de groupes différents trop proches.</summary>
    public double GroupSeparationStiffness { get; init; } = 0.3;

    /// <summary>Attraction faible vers le centre de la famille trouvée par la matrice d’adjacence.</summary>
    public double BlockStiffness { get; init; } = 0.01;

    /// <summary>Ressort vers la position de départ : garde la disposition imaginée par l’utilisateur.</summary>
    public double AnchorStiffness { get; init; } = 0.02;

    /// <summary>Facteur d’ancrage d’un texte libre (non relié) : il est « très libre ».</summary>
    public double FreeTextAnchorFactor { get; init; } = 0.3;

    /// <summary>Répulsion entre une forme et un lien qui passe trop près d’elle sans la concerner.</summary>
    public double EdgeClearanceStiffness { get; init; } = 0.4;

    // ----- Déroulement -----

    /// <summary>Nombre de tours « relaxation puis échanges ».</summary>
    public int Rounds { get; init; } = 4;

    /// <summary>Itérations de la relaxation principale de chaque tour.</summary>
    public int RelaxationIterations { get; init; } = 250;

    /// <summary>Itérations de la courte relaxation qui suit un échange, avant de le juger.</summary>
    public int SwapRelaxationIterations { get; init; } = 20;

    /// <summary>Température de départ : déplacement maximal d’une forme par itération au premier tour.</summary>
    public double InitialTemperature { get; init; } = 40;

    /// <summary>Température de départ des tours suivants (on affine sans tout bouleverser).</summary>
    public double RefinementTemperature { get; init; } = 15;

    /// <summary>Température finale de chaque relaxation.</summary>
    public double FinalTemperature { get; init; } = 0.5;

    /// <summary>Le vrai tracé des liens est recalculé toutes les N itérations de relaxation.</summary>
    public int RouteRefreshInterval { get; init; } = 5;

    /// <summary>Nombre maximal de déplacements ciblés (forme poussée hors d’un lien) évalués sur l’ensemble du calcul.</summary>
    public int MaximumObstacleEvaluations { get; init; } = 120;

    /// <summary>Nombre maximal de formes écartées d’un lien trop proche évaluées à la fin du calcul.</summary>
    public int MaximumClearanceEvaluations { get; init; } = 80;

    /// <summary>
    /// Rapproche, à la fin, les formes reliées à une seule autre et placées à plus de <see cref="LinkRestLength"/>
    /// d’elle : chacune est tirée par son lien et pousse les formes sur son passage.
    /// </summary>
    public bool PullLeaves { get; init; } = true;

    /// <summary>Écart de bord à bord visé par le tirage d’une forme reliée à une seule autre.</summary>
    public double LeafTargetGap { get; init; } = 80;

    /// <summary>Force maximale du ressort qui tire la forme (les contacts, plus raides, l’arrêtent).</summary>
    public double LeafPullForce { get; init; } = 4;

    /// <summary>Déplacement d’une forme à chaque pas du tirage, par unité de force (la vitesse, sans changer l’équilibre).</summary>
    public double LeafPullMobility { get; init; } = 1.5;

    /// <summary>Déplacement maximal d’une forme à chaque pas du tirage (px).</summary>
    public double LeafPullStep { get; init; } = 6;

    /// <summary>
    /// Portée du balayage devant la forme tirée (px, depuis son bord avant) : les formes du couloir plus proches sont
    /// écartées sur le côté avant qu’elle les touche.
    /// </summary>
    public double LeafSweepReach { get; init; } = 60;

    /// <summary>Pas au plus par tirage.</summary>
    public int LeafPullIterations { get; init; } = 200;

    /// <summary>Le tirage est noté tous les N pas : images parmi lesquelles la plus avancée valable est gardée.</summary>
    public int LeafPullFrameInterval { get; init; } = 5;

    /// <summary>
    /// Profondeur de poussée : la forme tirée pousse des formes (1), qui en poussent d’autres (2)… Au-delà, une forme est
    /// un mur. Illimitée par défaut : toute forme du diagramme peut être poussée de proche en proche (seule la voisine
    /// reste fixe) ; l’ancrage des formes poussées limite l’étendue de la poussée.
    /// </summary>
    public int LeafPushDepth { get; init; } = int.MaxValue;

    /// <summary>Écart en dessous duquel deux formes se repoussent pendant le tirage (ou leur écart de départ, s’il est plus petit).</summary>
    public double LeafContactGap { get; init; } = 30;

    /// <summary>Raideur de l’ancrage qui retient une forme poussée vers sa place au début du tirage.</summary>
    public double LeafPushAnchorStiffness { get; init; } = 0.02;

    /// <summary>Tours au plus sur l’ensemble des formes reliées à une seule autre.</summary>
    public int LeafPullRounds { get; init; } = 3;

    /// <summary>
    /// Écarts de bord à bord essayés, du plus court au plus long, pour la place de repli d’une forme dont le tirage est
    /// bloqué.
    /// </summary>
    public IReadOnlyList<double> LeafGaps { get; init; } = [80, 120, 160];

    /// <summary>Raccourcissement minimal, en pixels, pour garder une forme tirée ou replacée.</summary>
    public double LeafMinimumGain { get; init; } = 24;

    /// <summary>
    /// Hausse du coût pondéré (hors déplacement) acceptée par pixel de lien gagné (dans la limite de
    /// <see cref="LeafMaximumCostRise"/>) : un peu d’espacement peut être perdu.
    /// </summary>
    public double LeafCostPerPixel { get; init; } = 0.5;

    /// <summary>
    /// Hausse maximale du coût pondéré pour rapprocher une forme reliée à une seule autre : moins que
    /// <see cref="GroupIntrusionWeight"/>, pour qu’aucune forme n’entre dans un autre groupe.
    /// </summary>
    public double LeafMaximumCostRise { get; init; } = 100;

    /// <summary>Évaluations au plus (images du tirage et places de repli) pour cette passe.</summary>
    public int MaximumLeafEvaluations { get; init; } = 240;

    /// <summary>Nombre maximal d’échanges évalués sur l’ensemble du calcul.</summary>
    public int MaximumSwapEvaluations { get; init; } = 150;

    // ----- Longs déplacements -----

    /// <summary>
    /// Nombre maximal de relocalisations évaluées sur l’ensemble du calcul : une forme mal placée est essayée
    /// loin de sa place, près de chacun de ses voisins ou à la place d’une autre forme.
    /// </summary>
    public int MaximumRelocationEvaluations { get; init; } = 160;

    /// <summary>Positions candidates (les plus prometteuses selon une estimation rapide) évaluées par relocalisation.</summary>
    public int RelocationCandidates { get; init; } = 4;

    /// <summary>Nombre maximal de déplacements de blocs (groupe ou famille retournés, tournés, échangés) évalués.</summary>
    public int MaximumBlockEvaluations { get; init; } = 60;

    /// <summary>Pas du recuit simulé (0 : pas de recuit). Chaque pas propose un mouvement et le juge.</summary>
    public int AnnealingSteps { get; init; } = 120;

    /// <summary>
    /// Température de départ du recuit, dans l’unité du coût pondéré : un mouvement qui coûte autant est accepté
    /// une fois sur e (≈ 37 %) au début. Elle baisse géométriquement jusqu’à <see cref="AnnealingEndTemperature"/>.
    /// </summary>
    public double AnnealingStartTemperature { get; init; } = 150;

    /// <summary>Température finale du recuit.</summary>
    public double AnnealingEndTemperature { get; init; } = 3;

    /// <summary>Graine de la suite pseudo-aléatoire du recuit : la même graine redonne exactement le même calcul.</summary>
    public ulong AnnealingSeed { get; init; } = 20261209;

    /// <summary>
    /// Coût d’une faute prioritaire (chevauchement, lien sous une forme) pour le recuit, qui a besoin d’une seule valeur.
    /// La décision finale, elle, reste lexicographique.
    /// </summary>
    public double AnnealingFaultCost { get; init; } = 400;

    /// <summary>Essayer aussi des départs calculés à partir des seuls liens (par couches, en grille par familles).</summary>
    public bool UseGlobalStarts { get; init; } = true;

    // ----- Poids de l’évaluation (en « pixels de déplacement équivalents ») -----

    /// <summary>
    /// Gain minimal (même unité que le coût pondéré) pour juger qu’une disposition est meilleure que celle de départ,
    /// quand les fautes prioritaires sont les mêmes : un diagramme déjà bon n’est pas bousculé pour un gain insignifiant.
    /// </summary>
    public double MinimumImprovement { get; init; } = 25;

    /// <summary>Coût d’un croisement de liens.</summary>
    public double CrossingWeight { get; init; } = 100;

    /// <summary>Coût d’un pixel d’écart manquant sous <see cref="Margin"/> entre deux formes.</summary>
    public double SpacingWeight { get; init; } = 1;

    /// <summary>Coût d’un pixel de groupe « mal distingué » (voir <see cref="Evaluation.LayoutEvaluator"/>).</summary>
    public double GroupWeight { get; init; } = 1;

    /// <summary>Coût d’une forme étrangère posée dans la zone d’un groupe.</summary>
    public double GroupIntrusionWeight { get; init; } = 150;

    /// <summary>Coût d’un pixel d’étalement d’une famille de la matrice d’adjacence au-delà de son rayon naturel.</summary>
    public double BlockSpreadWeight { get; init; } = 0.2;

    /// <summary>Coût d’un pixel d’éloignement de la position de départ (translation d’ensemble ignorée).</summary>
    public double DisplacementWeight { get; init; } = 0.05;
}
