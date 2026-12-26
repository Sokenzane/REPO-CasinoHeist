using System.Collections.Generic;

namespace CasinoHeist
{
    // French names and descriptions of this mod's config options (see LangConfig.cs).
    internal static partial class Lang
    {
        static readonly Dictionary<string, string> ConfigNamesFr = new Dictionary<string, string>
        {
            ["Language"] = "Langue",
            ["1. General"] = "1. Général",
            ["General"] = "Général",
            ["Enabled"] = "Activé",
            ["RewardK"] = "Récompense (K)",
            ["DevMenuEnabled"] = "Menu de test activé",
            ["DevMenuKey"] = "Touche du menu de test",
            ["Volume"] = "Volume",
            ["Help"] = "Aide",
            ["Trapdoor"] = "Trappe",
            ["Table"] = "Table",
            ["Dealer"] = "Croupier",
            ["Dev"] = "Dev",
            ["ShowHowToPlay"] = "Afficher le guide",
            ["HelpKey"] = "Touche d'aide",
            ["FixedSpot"] = "Emplacement fixe",
            ["HintCard"] = "Carte indice",
            ["CoverObject"] = "Objet de couverture",
            ["PlayerSeats"] = "Places de joueurs",
            ["HandsPerShop"] = "Mains par magasin",
            ["ConfirmTimeout"] = "Délai de validation",
            ["SpeakActions"] = "Annoncer les actions",
            ["CameraKey"] = "Touche de caméra",
            ["TurnTimer"] = "Temps par tour",
            ["CheatChance"] = "Chance de triche",
            ["CheatTells"] = "Indices de triche",
            ["BluffChance"] = "Chance de bluff",
            ["Accusations"] = "Dénonciations",
            ["AccuseKey"] = "Touche pour dénoncer",
            ["AccuseReward"] = "Prime de dénonciation",
            ["AccuseFine"] = "Amende de dénonciation",
        };

        static readonly Dictionary<string, string> ConfigDescFr = new Dictionary<string, string>
        {
            ["Help|ShowHowToPlay"] = "Affiche le guide automatiquement à la première place prise par lancement, à chaque fois, ou jamais.",
            ["Help|HelpKey"] = "Ouvre le guide une fois assis, même si l'aide automatique est coupée.",
            ["General|Enabled"] = "Active Casino Heist dans le magasin.",
            ["Trapdoor|FixedSpot"] = "Utilise toujours le premier emplacement sûr à chaque visite.",
            ["Trapdoor|HintCard"] = "Laisse un as qui pointe vers la trappe.",
            ["Trapdoor|CoverObject"] = "Ce qui cache la trappe.",
            ["Table|PlayerSeats"] = "Nombre de places jouables.",
            ["Table|HandsPerShop"] = "Nombre de manches max par visite. Zéro = jeu illimité.",
            ["Table|ConfirmTimeout"] = "Secondes après la première validation avant de ne distribuer que les mises validées. Zéro désactive.",
            ["Table|SpeakActions"] = "L'hôte annonce les actions acceptées avec la voix de l'avatar.",
            ["Table|CameraKey"] = "Passe de la vue de la table à la vue à la première personne.",
            ["Table|TurnTimer"] = "Secondes par main avant de rester automatiquement.",
            ["Dealer|CheatChance"] = "Chance en pourcentage que le croupier essaie d'échanger sa carte cachée.",
            ["Dealer|CheatTells"] = "Montre et joue des indices quand le croupier triche.",
            ["Dealer|BluffChance"] = "Chance en pourcentage que le croupier fasse diversion sans tricher. Ne fait jamais tricher plus souvent.",
            ["Dealer|Accusations"] = "Un joueur assis peut dénoncer le croupier après une diversion.",
            ["Dealer|AccuseKey"] = "Dénonce le croupier après une diversion.",
            ["Dealer|AccuseReward"] = "Prime si le croupier trichait vraiment, en multiple de la mise du dénonciateur.",
            ["Dealer|AccuseFine"] = "Amende si le croupier était honnête, en multiple de la mise du dénonciateur (au moins 1 K$, jamais plus que l'argent de l'équipe).",
            ["Dev|DevMenuEnabled"] = "Active les contrôles de test de l'hôte.",
            ["Dev|DevMenuKey"] = "Ouvre ou ferme le menu de test.",
        };
    }
}
