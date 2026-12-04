using LangStudio.Application.Abstractions;
using System.Text.RegularExpressions;

namespace LangStudio.Application.Services;

public sealed class NllbLanguageCodeMapper : ILanguageCodeMapper
{
    private static readonly Regex FloresCodeRegex =
        new("^[a-z]{3}_[A-Z][a-z]{3}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly IReadOnlyDictionary<string, string> BaseMap =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["af"] = "afr_Latn",
            ["am"] = "amh_Ethi",
            ["ar"] = "arb_Arab",
            ["az"] = "azj_Latn",
            ["be"] = "bel_Cyrl",
            ["bg"] = "bul_Cyrl",
            ["bn"] = "ben_Beng",
            ["bs"] = "bos_Latn",
            ["ca"] = "cat_Latn",
            ["cs"] = "ces_Latn",
            ["cy"] = "cym_Latn",
            ["da"] = "dan_Latn",
            ["de"] = "deu_Latn",
            ["el"] = "ell_Grek",
            ["en"] = "eng_Latn",
            ["es"] = "spa_Latn",
            ["et"] = "est_Latn",
            ["eu"] = "eus_Latn",
            ["fa"] = "pes_Arab",
            ["fi"] = "fin_Latn",
            ["fr"] = "fra_Latn",
            ["ga"] = "gle_Latn",
            ["gl"] = "glg_Latn",
            ["gu"] = "guj_Gujr",
            ["he"] = "heb_Hebr",
            ["hi"] = "hin_Deva",
            ["hr"] = "hrv_Latn",
            ["hu"] = "hun_Latn",
            ["hy"] = "hye_Armn",
            ["id"] = "ind_Latn",
            ["is"] = "isl_Latn",
            ["it"] = "ita_Latn",
            ["ja"] = "jpn_Jpan",
            ["ka"] = "kat_Geor",
            ["kk"] = "kaz_Cyrl",
            ["km"] = "khm_Khmr",
            ["kn"] = "kan_Knda",
            ["ko"] = "kor_Hang",
            ["lt"] = "lit_Latn",
            ["lv"] = "lvs_Latn",
            ["mk"] = "mkd_Cyrl",
            ["ml"] = "mal_Mlym",
            ["mn"] = "khk_Cyrl",
            ["mr"] = "mar_Deva",
            ["ms"] = "zsm_Latn",
            ["mt"] = "mlt_Latn",
            ["my"] = "mya_Mymr",
            ["nb"] = "nob_Latn",
            ["ne"] = "npi_Deva",
            ["nl"] = "nld_Latn",
            ["no"] = "nob_Latn",
            ["pa"] = "pan_Guru",
            ["pl"] = "pol_Latn",
            ["pt"] = "por_Latn",
            ["ro"] = "ron_Latn",
            ["ru"] = "rus_Cyrl",
            ["si"] = "sin_Sinh",
            ["sk"] = "slk_Latn",
            ["sl"] = "slv_Latn",
            ["sq"] = "als_Latn",
            ["sr"] = "srp_Cyrl",
            ["sv"] = "swe_Latn",
            ["sw"] = "swh_Latn",
            ["ta"] = "tam_Taml",
            ["te"] = "tel_Telu",
            ["th"] = "tha_Thai",
            ["tl"] = "tgl_Latn",
            ["tr"] = "tur_Latn",
            ["uk"] = "ukr_Cyrl",
            ["ur"] = "urd_Arab",
            ["uz"] = "uzn_Latn",
            ["vi"] = "vie_Latn",
            ["xh"] = "xho_Latn",
            ["zh"] = "zho_Hans",
            ["zu"] = "zul_Latn"
        };

    private static readonly IReadOnlyDictionary<string, string> SpecificMap =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["zh-hans"] = "zho_Hans",
            ["zh-cn"] = "zho_Hans",
            ["zh-sg"] = "zho_Hans",
            ["zh-hant"] = "zho_Hant",
            ["zh-tw"] = "zho_Hant",
            ["zh-hk"] = "zho_Hant",
            ["sr-latn"] = "srp_Latn",
            ["sr-cyrl"] = "srp_Cyrl",
            ["uz-cyrl"] = "uzn_Cyrl",
            ["uz-latn"] = "uzn_Latn",
            ["az-cyrl"] = "azb_Arab",
            ["az-latn"] = "azj_Latn",
            ["pt-br"] = "por_Latn",
            ["pt-pt"] = "por_Latn",
            ["pa-arab"] = "pbt_Arab",
            ["pa-guru"] = "pan_Guru"
        };

    public string ToEngineLanguageCode(string languageCode)
    {
        if (string.IsNullOrWhiteSpace(languageCode))
        {
            return languageCode;
        }

        var trimmedCode = languageCode.Trim();
        if (FloresCodeRegex.IsMatch(trimmedCode))
        {
            return trimmedCode;
        }

        var normalized = trimmedCode.Replace('_', '-');
        if (SpecificMap.TryGetValue(normalized, out var specificMapped))
        {
            return specificMapped;
        }

        var neutral = normalized.Split('-')[0];
        if (BaseMap.TryGetValue(neutral, out var neutralMapped))
        {
            return neutralMapped;
        }

        return trimmedCode;
    }
}
