namespace ArchiViewer.ShapeLibrary.Icons;

/// <summary>
/// Tracés des logos fournis (dessins originaux et génériques, sans marque) : syntaxe des chemins SVG, boîte de
/// 24 × 24, dessinés au trait avec des bouts ronds (un segment presque nul, « h.01 », donne un point).
/// </summary>
public static class ShapeIcons
{
    // ----- Vignettes des formes de base : le contour du type de forme, en petit -----

    public const string Rectangle = "M6 6h12a2 2 0 0 1 2 2v8a2 2 0 0 1 -2 2H6a2 2 0 0 1 -2 -2V8a2 2 0 0 1 2 -2z";
    public const string Ellipse = "M2 12a10 7 0 1 0 20 0a10 7 0 1 0 -20 0";
    public const string Diamond = "M12 3l9 9l-9 9l-9 -9z";
    public const string Text = "M5 6h14 M12 6v13 M9 19h6";
    public const string Note = "M4 4h16v16H4z M4 9h16 M8 13h8 M8 16h5";
    public const string Triangle = "M12 3l10 18H2z";
    public const string Hexagon = "M7 4h10l5 8l-5 8H7l-5 -8z";
    public const string Octagon = "M8.5 3h7l5.5 5.5v7l-5.5 5.5h-7L3 15.5v-7z";
    public const string Parallelogram = "M7 5h15l-5 14H2z";
    public const string Cylinder = "M4 6a8 3 0 1 0 16 0a8 3 0 1 0 -16 0 M4 6v12a8 3 0 0 0 16 0V6";
    public const string Document = "M4 3h16v15c-4 -3 -8 4 -16 1z";
    public const string CloudShape = "M7 19a4 4 0 0 1 -1 -7.9a6 6 0 0 1 11.6 -1.6a4.5 4.5 0 0 1 -0.6 9.5z";

    // ----- Logos des icônes -----

    public const string Server = "M4 4h16v6H4z M4 14h16v6H4z M7 7h.01 M7 17h.01 M11 7h6 M11 17h6";
    public const string Database = "M4 6a8 3 0 1 0 16 0a8 3 0 1 0 -16 0 M4 6v12a8 3 0 0 0 16 0V6 M4 12a8 3 0 0 0 16 0";
    public const string Cache = "M13 2L4 14h7l-1 8l9-12h-7z";
    public const string Storage = "M3 13h18v6H3z M3 13l3-8h12l3 8 M7 16h.01 M11 16h.01";
    public const string MessageQueue = "M2 8h5v8H2z M9.5 8h5v8h-5z M17 8h5v8h-5z M4.5 4h15 M17 2l2.5 2l-2.5 2";
    public const string EventBus = "M2 12h20 M6 12V8 M12 12v4 M18 12V8 M4.5 6.5a1.5 1.5 0 1 0 3 0a1.5 1.5 0 1 0 -3 0 M10.5 17.5a1.5 1.5 0 1 0 3 0a1.5 1.5 0 1 0 -3 0 M16.5 6.5a1.5 1.5 0 1 0 3 0a1.5 1.5 0 1 0 -3 0";
    public const string ApiGateway = "M3 20V9l9-5l9 5v11 M8 20v-6h8v6 M3 20h18 M10 10h4";
    public const string LoadBalancer = "M9 3h6v4H9z M12 7v4 M5 11h14 M5 11v4 M12 11v4 M19 11v4 M3 15h4v4H3z M10 15h4v4h-4z M17 15h4v4h-4z";
    public const string Container = "M12 2l9 5v10l-9 5l-9-5V7z M3 7l9 5l9-5 M12 12v10";
    public const string Function = "M7 4c2 0 3 1 4 3l7 13 M11.5 9L6 20";
    public const string Cloud = "M7 18h10a4 4 0 0 0 0.5 -7.97A6 6 0 0 0 6.1 9.1A4.5 4.5 0 0 0 7 18z";
    public const string Globe = "M3 12a9 9 0 1 0 18 0a9 9 0 1 0 -18 0 M3 12h18 M12 3a14 14 0 0 1 0 18 M12 3a14 14 0 0 0 0 18";
    public const string User = "M8 7a4 4 0 1 0 8 0a4 4 0 1 0 -8 0 M4 21v-1a6 6 0 0 1 6 -6h4a6 6 0 0 1 6 6v1";
    public const string Team = "M5 8a3 3 0 1 0 6 0a3 3 0 1 0 -6 0 M2 20v-1a5 5 0 0 1 5 -5h2a5 5 0 0 1 5 5v1 M14 5.5a3 3 0 1 1 0 5 M17 14a5 5 0 0 1 5 5v1";
    public const string Browser = "M3 5h18v14H3z M3 9h18 M6 7h.01 M9 7h.01";
    public const string Mobile = "M7 2h10v20H7z M11 18h2";
    public const string Workstation = "M3 4h18v12H3z M8 20h8 M12 16v4";
    public const string Lock = "M5 11h14v10H5z M8 11V7a4 4 0 0 1 8 0v4 M12 15v2";
    public const string Key = "M4 15a4 4 0 1 0 8 0a4 4 0 1 0 -8 0 M10.8 12.2L20 3 M17 6l3 3 M15 8l2 2";
    public const string Log = "M6 2h9l5 5v15H6z M15 2v5h5 M9 12h8 M9 16h8 M9 8h3";
    public const string Monitoring = "M3 4h18v14H3z M6 12h3l2-4l2 7l2-3h3 M8 21h8";

    // ----- Structure de code : logos des éléments C# (à gauche du titre de leur note) -----

    public const string Namespace = "M9 3c-2 0 -3 1 -3 3v3c0 1.5 -1 3 -2.5 3c1.5 0 2.5 1.5 2.5 3v3c0 2 1 3 3 3 M15 3c2 0 3 1 3 3v3c0 1.5 1 3 2.5 3c-1.5 0 -2.5 1.5 -2.5 3v3c0 2 -1 3 -3 3";
    public const string Class = "M4 4h16v16H4z M4 9h16 M4 14h16";
    public const string AbstractClass = "M7 4h14l-3 16H4z M6.06 9h14 M5.13 14h14";
    public const string Interface = "M2 12h10 M12 12a4.5 4.5 0 1 0 9 0a4.5 4.5 0 1 0 -9 0";
    public const string Struct = "M4 4h16v16H4z M4 12h16 M12 4v16";
    public const string Record = "M5 3h14v18H5z M8 8h8 M8 12h8 M8 16h5";
    public const string Enum = "M5 7h.01 M5 12h.01 M5 17h.01 M9 7h10 M9 12h10 M9 17h10";
    public const string Delegate = "M3 12h13 M12 7l5 5l-5 5 M20 6v12";
    public const string Attribute = "M9 4H5v16h4 M15 4h4v16h-4 M12 12h.01";
    public const string Exception = "M12 3l10 18H2z M12 10v5 M12 18h.01";
    public const string Method = "M9 4c-3.5 4 -3.5 12 0 16 M15 4c3.5 4 3.5 12 0 16";
    public const string Property = "M4 9h13 M14 6l3 3l-3 3 M20 15H7 M10 12l-3 3l3 3";
    public const string Field = "M3 9h18v6H3z M7 12h.01 M11 12h6";
    public const string Event = "M13 2L5 13h6l-1 9l8-11h-6z";
    public const string Constructor = "M4 4h16v16H4z M12 8v8 M8 12h8";

    // ----- Décisions et pipelines -----

    public const string Terminal = "M8 6h8a6 6 0 0 1 0 12H8a6 6 0 0 1 0 -12z";
    public const string SubProcess = "M3 5h18v14H3z M7 5v14 M17 5v14";
    public const string Trigger = "M7 4l12 8l-12 8z";
    public const string Build = "M3 14h8v6H3z M13 14h8v6h-8z M8 6h8v6H8z";
    public const string Tests = "M10 6h11 M10 12h11 M10 18h11 M3 6l1.5 1.5L7 5 M3 12l1.5 1.5L7 11 M3 18l1.5 1.5L7 17";
    public const string Approval = "M3 12a9 9 0 1 0 18 0a9 9 0 1 0 -18 0 M8 12l3 3l5 -6";
    public const string Rejection = "M3 12a9 9 0 1 0 18 0a9 9 0 1 0 -18 0 M9 9l6 6 M15 9l-6 6";
    public const string QualityGate = "M5 21V3 M19 21V3 M5 8h14 M5 13h14 M9 8l-4 5 M14 8l-4 5 M19 8l-4 5";
    public const string Deployment = "M12 15V3 M7 8l5 -5l5 5 M4 15v4a2 2 0 0 0 2 2h12a2 2 0 0 0 2 -2v-4";
    public const string Artifact = "M3 7l9 -4l9 4v10l-9 4l-9 -4z M3 7l9 4l9 -4 M12 11v10 M7.5 5l9 4";
    public const string Wait = "M6 3h12 M6 21h12 M7 3c0 6 10 6 10 18 M17 3c0 6 -10 6 -10 18";
    public const string Parallel = "M3 12h5 M8 12l4 -6h8 M8 12l4 6h8 M17 3l3 3l-3 3 M17 15l3 3l-3 3";
    public const string Merge = "M3 6h8l4 6h6 M3 18h8l4 -6 M18 9l3 3l-3 3";
    public const string Loop = "M20 12a8 8 0 1 1 -2.34 -5.66 M20 4v5h-5";
    public const string Notification = "M6 17v-6a6 6 0 0 1 12 0v6l2 2H4z M10 21h4";
}
