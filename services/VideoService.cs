using FaceApp2.Models;
using FaceApp2.Sources;
using Microsoft.Extensions.Options;
using Npgsql;
using System;
using System.Text.RegularExpressions;
using System.Text.Json;
using System.IO;

namespace FaceApp2.services
{
    public class VideoService
    {
        private readonly ILogger<VideoService> _logger;

        public VideoService(ILogger<VideoService> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Получить ссылку на видео по имени
        /// </summary>
        

        public List<string> GetStringLink()
        {
            Console.WriteLine($"Метод GetUrlVideo вызван!");
            _logger.LogInformation($"Метод GetUrlVideo вызван!");

            List<string> urls1 = new List<string>();

            string jsonLinksPath = "wwwroot/MyLinksJson/links.json";

            if (!File.Exists(jsonLinksPath))
            {
                _logger.LogError($"Файл {jsonLinksPath} не найден!");
                return null;
            }

            try
            {
                var jsonContent = File.ReadAllText(jsonLinksPath);

                var jsonDok = JsonSerializer.Deserialize<JsonElement>(jsonContent);

                foreach (var link in jsonDok.GetProperty("urls").EnumerateArray())
                {
                    urls1.Add(link.GetString());
                }
                return urls1;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Ошибка при чтении или десериализации файла {jsonLinksPath}: {ex.Message}");
                return null;
            }



            /* List<string> urls = new List<string>()
             {
                 "https://drive.google.com/uc?export=download&id=1Pc6dOA6nJ-yz2_yhAAR-DzaO5ijQaSAl",
                 "https://drive.google.com/uc?export=download&id=1kgvZpCCJT119rJPN-SzcqiXCuld8SL2_",
                 "https://drive.google.com/uc?export=download&id=1VpXW2crvH5YvlCYViojrff2U2VISP2AK",
                 "https://drive.google.com/uc?export=download&id=1JDcLgAoJlKT0MghEtEziedaPfTDHglKf",
                 "https://drive.google.com/uc?export=download&id=1tA1paQj5pJyCiv9ekxw37tkCpVFH_xma",
                 "https://drive.google.com/uc?export=download&id=1CgyOnyuJbgHKG5_PWgJK-Wg00IXaIyQf",
                 "https://drive.google.com/uc?export=download&id=1C7NGt8YzuTwTv3V3UEiHdLxE92fjugoV",
                 "https://drive.google.com/uc?export=download&id=14vo1WOyldodrGEZ9fHuyMBy9yFqUKpTm",
                 "https://drive.google.com/uc?export=download&id=1o5qsBciHUkOFYtCjSd8z1bZhT64UYlHL",
                 "https://drive.google.com/uc?export=download&id=1su9HHoI77h_vW-TEtyefOO9KzYcMLV6V",
                 "https://drive.google.com/uc?export=download&id=1Awsrc1UIx-CAG1rweJdn6EpKgTmjZ5qo",
                 "https://drive.google.com/uc?export=download&id=19RMng4-6qpaRdy1NHy3awGMKSlp1RsQD";
                 "https://drive.google.com/uc?export=download&id=1-o4x6KkrHl9lVTWUDpWl6lcRutR4Nuvc";
                 "https://drive.google.com/uc?export=download&id=1VH1vWBw-tyVChTOu9I0h7IlWL-d9XGdV";
                 "https://drive.google.com/uc?export=download&id=1SHpmbW6BVQNMRADvCJgZ_8LRmXSsZtms";
                 "https://drive.google.com/uc?export=download&id=1wA0LwgldPg8Cwk1q2-IM52sgqgL4mLgx";
                 "https://drive.google.com/uc?export=download&id=10S76mPb46Q3U3121PCeIvu6KxpL-d7rA";
                 "https://drive.google.com/uc?export=download&id=1LH5dWyRlO_XBPCupgNf7d4mGe6HMwF3b";

             string url_18 = "https://drive.google.com/uc?export=download&id=1XVtampp4cLC4MDRm5AJDcvCoAsFaZMrm";

             string url_19 = "https://drive.google.com/uc?export=download&id=1FiAYM3wzjMVDC6_Pmm-NO8rC7RTM4n1I";

             string url_20 = "https://drive.google.com/uc?export=download&id=1dZ5C0-oW1TyOKf4Tkqd-R2mN73kHaSZK";

             string url_21 = "https://drive.google.com/uc?export=download&id=150-rkaDH3leYioeRX-JRFZfDbzxIOYlg";

             string url_22 = "https://drive.google.com/uc?export=download&id=19qwwsN7pb3fCu7RSNOgL3cnOpblNdGvP";

             string url_23 = "https://drive.google.com/uc?export=download&id=1Ef092ZVqfWMmQim2KwmN24jbIShnfJ0d";

             string url_24 = "https://drive.google.com/uc?export=download&id=1rkyyZrc83ylRx0QkbNBVVFuWlx5AMrnC";

             string url_25 = "https://drive.google.com/uc?export=download&id=1CPoZ8L7cEkV0SOw0Cf4Kuzwj939K4mLR";

             string url_26 = "https://drive.google.com/uc?export=download&id=19LEMLnNJfvAV7FqVmWxyFJXF63V8_AkH";

             string url_27 = "https://drive.google.com/uc?export=download&id=1ePiqZu5TQ-5L1gxoqLRBL6CTG4xiS6Y3";

             string url_28 = "https://drive.google.com/uc?export=download&id=1BWh7SgVxYJXo0vlSsyGDRgP0JSk2NBG0";

             string url_29 = "https://drive.google.com/uc?export=download&id=1gJ4nZUEuO5BKC_Gqs5QRAdkS__F_sO1j";

             string url_30 = "https://drive.google.com/uc?export=download&id=1bzFy2WiBRlEFvSHI9x_atAacyKy1VWlN";

             string url_31 = "https://drive.google.com/uc?export=download&id=1x2r3TlpCzAgHEW9fmFm0MH6t0T7yc_CK";

             string url_32 = "https://drive.google.com/uc?export=download&id=1G18ujEPJpn1C2_QxBKHE1FV60Kt-o9LO";

             string url_33 = "https://drive.google.com/uc?export=download&id=1zBvzuw6UA8OWfq-2u151QiTUE1gwjYpU";

             string url_34 = "https://drive.google.com/uc?export=download&id=1rva8A3cRXL5bIPXrp4WNVnGie56G-jo_";

             string url_35 = "https://drive.google.com/uc?export=download&id=1iTghg4iQyQ4PNjWOFva9C9h0COva4QIi";

             string url_36 = "https://drive.google.com/uc?export=download&id=1nMQT4lH_ksZkusOo2zUEW33sXiOq5fzy";

             string url_37 = "https://drive.google.com/uc?export=download&id=14Ywvoz8ILdz5dlO76dNcmPrmL7IHln7P";

             string url_38 = "https://drive.google.com/uc?export=download&id=1f0QL7EkFRV8QIUVlUUAQgfluEPiJDF38";

             string url_39 = "https://drive.google.com/uc?export=download&id=10pGKohWHDI1l7NyykGQEEVpVo1HzOR2N";

             string url_40 = "https://drive.google.com/uc?export=download&id=17k7Gymw5S7PrAm6ikPUpIZDQn7xDS5KR";

             string url_41 = "https://drive.google.com/uc?export=download&id=1kfiV_JpCszk55YmAoQvI16eP8AMEXOwE";

             string url_42 = "https://drive.google.com/uc?export=download&id=1oH5HnITcfyHTp__RB-QeuxG6_A9UeBPU";

             string url_43 = "https://drive.google.com/uc?export=download&id=1X3ltxP_OWzz8KAGyQt80or-_wYstkPGV";

             string url_44 = "https://drive.google.com/uc?export=download&id=1DUz07JyqN6QqbxmMlhbXiKd8KbH8zRNZ";

             string url_45 = "https://drive.google.com/uc?export=download&id=1Yhmlt_p4LfxxPe76n83oh6X92TXBdrtv";

             string url_46 = "https://drive.google.com/uc?export=download&id=1f_5kJaHk1HOR9J4CH9iLd1oFfgTmFRo_";

             string url_47 = "https://drive.google.com/uc?export=download&id=1uPJlr6oIqdOiwg4MdpgnFXSaHJ0kaboz";

             string url_48 = "https://drive.google.com/uc?export=download&id=1hMt4N1EetsHG3fzrsIOdHoeClAM0vhhz";

             string url_49 = "https://drive.google.com/uc?export=download&id=1d4aqm_JiB7Hgd3rB3BaLiwqq_KrbrJBd";
             string url_50 = "https://drive.google.com/uc?export=download&id=1LPpDlus5nSSpDiFzpS1iO-7OXRt8m4fK";

             string url_51 = "https://drive.google.com/uc?export=download&id=1aTtjPGyf0W9lCTerCHc5haLAEJUFpAdB";

             string url_52 = "https://drive.google.com/uc?export=download&id=1keoz_oyPAEbGtu3BOnVV_ZW-kZ6JtBJG";
             string url_53 = "https://drive.google.com/uc?export=download&id=10Q2ceokWk4qdjxnafscncmbzXTHuB6Kf";

             string url_54 = "https://drive.google.com/uc?export=download&id=1_ZfVzXvYNPoWEDi-Jph8pWvInYpoCBbT";

             string url_55 = "https://drive.google.com/uc?export=download&id=1aO8kArAJAj9nbo8oi7cVBgqPOyTdP0fk";

             string url_56 = "https://drive.google.com/uc?export=download&id=18GYORWYBUhd6WErSiHGoQdGmgP7QeYSc";

             string url_57 = "https://drive.google.com/uc?export=download&id=1mpt2T5aIHTBh1dHNqxgl-oYFmOQdwjX6";

             string url_58 = "https://drive.google.com/uc?export=download&id=1dEmg4jw4IpjMYGFj6NPZYMpfshCLY6go";

             string url_59 = "https://drive.google.com/uc?export=download&id=1hwyCnIGC566JLo5psjIn79_W8U1WzXs3";

             string url_60 = "https://drive.google.com/uc?export=download&id=1xgeuN8CJVfemesZ9A8WNL6caWXzgiEh7";

             string url_61 = "https://drive.google.com/uc?export=download&id=1O8QlHpZRIq8g3AMkfZn5F9934sp4zobW";

             string url_62 = "https://drive.google.com/uc?export=download&id=1AEs6RiufMx7Rnyuq80RPIjPVctFU_1yH";

             string url_63 = "https://drive.google.com/uc?export=download&id=1k1VWL3k_IRZv2NnrIMi5AIrXwiz8zV6A";

             string url_64 = "https://drive.google.com/uc?export=download&id=13oHxRelJsgudLkFnW_1jePAQ6ZhWea64";

             string url_65 = "https://drive.google.com/uc?export=download&id=1UqtIqB9pVwfH0af-pzmXnlmxKpkjnlUT";

             string url_66 = "https://drive.google.com/uc?export=download&id=13GT16Tk11vstEUZwu3PTXq7cGFmVbhWS";

             string url_67 = "https://drive.google.com/uc?export=download&id=1DktJ_D1KsN3XyrO4aq30Ci63AVvxSi6B";

             string url_68 = "https://drive.google.com/uc?export=download&id=1jYjZtV6upyRJT0Fv5QmLCxP4RHiqlDYI";

             string url_69 = "https://drive.google.com/uc?export=download&id=1FY9KEuYNqwBlHQ_o1MmW_zoteIy6t_6B";

             string url_70 = "https://drive.google.com/uc?export=download&id=11Vx7W2XFV1JYCP1t-oQ5cNPEc40xMSlA";

             string url_71 = "https://drive.google.com/uc?export=download&id=1Chb1N7DgF5fYPE7rD8vaJ7XcuvaBeRI_";

             string url_72 = "https://drive.google.com/uc?export=download&id=1J3QVHB00WlaM_42QshSnxLTly0sDwMJa";

             string url_73 = "https://drive.google.com/uc?export=download&id=1TNoMMKObOD9qieGoKtfnkxK1Hww8kx2-";

             string url_74 = "https://drive.google.com/uc?export=download&id=1MjqZ3S-fteo-lzolwYrOesbjWywForDt";

             string url_75 = "https://drive.google.com/uc?export=download&id=1RrtBksMZAita3xz1FB8sbLhfKVRDGz4r";

             string url_76 = "https://drive.google.com/uc?export=download&id=1C6dIxreaxr4hfrZd2swU_RzmhuU2C4_S";

             string url_77 = "https://drive.google.com/uc?export=download&id=1HCnG0zpIyp8j6jIDbDfSgeEX64dTnVb9";

             string url_78 = "https://drive.google.com/uc?export=download&id=1nbSvR2YsI5k98iai0El-3zdzZRBTGFbF";

             string url_79 = "https://drive.google.com/uc?export=download&id=1K0XHw2FR7Nree_7c6fD221bTBxgO8FCk";

             string url_80 = "https://drive.google.com/uc?export=download&id=1L6Wh8EFHEapzr74BFwSRbHSSAJID1izS";

             string url_81 = "https://drive.google.com/uc?export=download&id=1TZQVU6R3qgxLY7t7gIycif-gRHef9Jc3";
             string url_82 = "https://drive.google.com/uc?export=download&id=1YIo1yBdPnGUvNkEVdWSkmTBWafdHVPkL";

             string url_83 = "https://drive.google.com/uc?export=download&id=1Mfr2NyFDD9jKIsexkFv998CkBrs6RbGB";

             string url_84 = "https://drive.google.com/uc?export=download&id=1x9luuoBtm6UEsP2Ly_NU3eUIvJ8dYDdd";

             string url_85 = "https://drive.google.com/uc?export=download&id=1dkaUd7vgiXL4fIkluy1uaM2JHSkLkM3r";
             string url_86 = "https://drive.google.com/uc?export=download&id=1U8J-FVFEmPvbWjAVsGjdwr_ayDIdL7Qm";

             string url_87 = "https://drive.google.com/uc?export=download&id=17BsDSi20C-P_GPNoV7mg3hFNS5HJetP5";

             string url_88 = "https://drive.google.com/uc?export=download&id=10gl2wKdkZV2fnoHunJ3Anp14XVBCVGV9";

             string url_89 = "https://drive.google.com/uc?export=download&id=1LFN3vRAT4NO-wzglfu71MaON67pOTqtb";

             string url_90 = "https://drive.google.com/uc?export=download&id=1OP3ArpH-M-mKOFP1OC3jeXaQA_JekWaH";

             string url_91 = "https://drive.google.com/uc?export=download&id=1IHzflfOfA_ydIlIRizD7y2j71yxQp8Ge";

             string url_92 = "https://drive.google.com/uc?export=download&id=1LE0z4OaODiJ5cJQjK6mX_fXP4ROKlYxR";

             string url_93 = "https://drive.google.com/uc?export=download&id=1HZ0NU_OpVsBODfr4zOJLp9hqeSnoT1lG";
             string url_94 = "https://drive.google.com/uc?export=download&id=1sRUw8FY5Io2qqRJZOIhdN3VwdRpi2Hk9";

             string url_95 = "https://drive.google.com/uc?export=download&id=1rWmzcjJvrQWiqS2umn7pmcEE-3CX0Kw1";

             string url_96 = "https://drive.google.com/uc?export=download&id=1tH-rbdWXyPZRcg7wH4Zbb-98h7R6oYI4";

             string url_97 = "https://drive.google.com/uc?export=download&id=1JOYeSQ5lkhTzojFViFagDm4ReRLZUekU";
             string url_98 = "https://drive.google.com/uc?export=download&id=1rkBNL5M3fg2DBw_j5E7vwpfIE7UoOqOf";
             string url_99 = "https://drive.google.com/uc?export=download&id=1Rh3aUx7c9pKiJkVPRN0PoEwWeFZRl7Ag";
             string url_100 = "https://drive.google.com/uc?export=download&id=1ACDKm1a5ll-s_9aVs-7IWsDFhF7Ijv-D";
             string url_101 = "https://drive.google.com/uc?export=download&id=1MOTJSpUj46kLL8c8Fje4USgIJTYAyYR9";

             string url_102 = "https://drive.google.com/uc?export=download&id=1BkAPFILlasULUStmljPqF0asyb0p8ypR";
             string url_103 = "https://drive.google.com/uc?export=download&id=1TG9FmRiHp7LVEquVsS_8-7NZ2TStyTlC";

             string url_104 = "https://drive.google.com/uc?export=download&id=1a04TNbtnnEpzd9gpBG5dFK7mgwHgFEFQ";

             string url_105 = "https://drive.google.com/uc?export=download&id=1qx30TmYVUNpIKUL8L9OeoLmdIbowUx-3";
             string url_106 = "https://drive.google.com/uc?export=download&id=1_90FzfAHYHDBug5qPpTwSlN5tdU8PcKH";

             string url_107 = "https://drive.google.com/uc?export=download&id=1k877XPPhqv3D-rXI5d1ZseQMr_R9t5rZ";

             string url_108 = "https://drive.google.com/uc?export=download&id=17AYK4FPvtu64NA7w5nO9mwg3AcmidZ4a";
             string url_109 = "https://drive.google.com/uc?export=download&id=1P6ZQZfcZ7BTTXO1qjdgDIketiC6WfrOe";
             string url_110 = "https://drive.google.com/uc?export=download&id=1kVrSrDzV8-n60Zgv7PhvK260xw42sYbu";
             string url_111 = "https://drive.google.com/uc?export=download&id=15CX9V74L0Wsv1Gi5oZj-InIuX5WokOAv";
             string url_112 = "https://drive.google.com/uc?export=download&id=1xZho_1dz2aKOROxMqTmH796ZhC-L2FYD";
             string url_113 = "https://drive.google.com/uc?export=download&id=1L9ooWwYBSalT67-peoocTPoVXLpZHcSk";

             };*/



            //string url_0 = "https://drive.google.com/uc?export=download&id=1Pc6dOA6nJ-yz2_yhAAR-DzaO5ijQaSAl";

            //string url_1 = "https://drive.google.com/uc?export=download&id=1kgvZpCCJT119rJPN-SzcqiXCuld8SL2_";

            //string url_2 = "https://drive.google.com/uc?export=download&id=1VpXW2crvH5YvlCYViojrff2U2VISP2AK";

            /*string url_3 = "https://drive.google.com/uc?export=download&id=1JDcLgAoJlKT0MghEtEziedaPfTDHglKf";

            string url_4 = "https://drive.google.com/uc?export=download&id=1tA1paQj5pJyCiv9ekxw37tkCpVFH_xma";

            string url_5 = "https://drive.google.com/uc?export=download&id=1CgyOnyuJbgHKG5_PWgJK-Wg00IXaIyQf";

            string url_6 = "https://drive.google.com/uc?export=download&id=1C7NGt8YzuTwTv3V3UEiHdLxE92fjugoV";

            string url_7 = "https://drive.google.com/uc?export=download&id=14vo1WOyldodrGEZ9fHuyMBy9yFqUKpTm";

            string url_8 = "https://drive.google.com/uc?export=download&id=1o5qsBciHUkOFYtCjSd8z1bZhT64UYlHL";

            string url_9 = "https://drive.google.com/uc?export=download&id=1su9HHoI77h_vW-TEtyefOO9KzYcMLV6V";
            string url_10 = "https://drive.google.com/uc?export=download&id=1Awsrc1UIx-CAG1rweJdn6EpKgTmjZ5qo";

            string url_11 = "https://drive.google.com/uc?export=download&id=19RMng4-6qpaRdy1NHy3awGMKSlp1RsQD";

            string url_12 = "https://drive.google.com/uc?export=download&id=1-o4x6KkrHl9lVTWUDpWl6lcRutR4Nuvc";

            string url_13 = "https://drive.google.com/uc?export=download&id=1VH1vWBw-tyVChTOu9I0h7IlWL-d9XGdV";

            string url_14 = "https://drive.google.com/uc?export=download&id=1SHpmbW6BVQNMRADvCJgZ_8LRmXSsZtms";

            string url_15 = "https://drive.google.com/uc?export=download&id=1wA0LwgldPg8Cwk1q2-IM52sgqgL4mLgx";

            string url_16 = "https://drive.google.com/uc?export=download&id=10S76mPb46Q3U3121PCeIvu6KxpL-d7rA";

            string url_17 = "https://drive.google.com/uc?export=download&id=1LH5dWyRlO_XBPCupgNf7d4mGe6HMwF3b";

            string url_18 = "https://drive.google.com/uc?export=download&id=1XVtampp4cLC4MDRm5AJDcvCoAsFaZMrm";

            string url_19 = "https://drive.google.com/uc?export=download&id=1FiAYM3wzjMVDC6_Pmm-NO8rC7RTM4n1I";

            string url_20 = "https://drive.google.com/uc?export=download&id=1dZ5C0-oW1TyOKf4Tkqd-R2mN73kHaSZK";

            string url_21 = "https://drive.google.com/uc?export=download&id=150-rkaDH3leYioeRX-JRFZfDbzxIOYlg";

            string url_22 = "https://drive.google.com/uc?export=download&id=19qwwsN7pb3fCu7RSNOgL3cnOpblNdGvP";

            string url_23 = "https://drive.google.com/uc?export=download&id=1Ef092ZVqfWMmQim2KwmN24jbIShnfJ0d";

            string url_24 = "https://drive.google.com/uc?export=download&id=1rkyyZrc83ylRx0QkbNBVVFuWlx5AMrnC";

            string url_25 = "https://drive.google.com/uc?export=download&id=1CPoZ8L7cEkV0SOw0Cf4Kuzwj939K4mLR";

            string url_26 = "https://drive.google.com/uc?export=download&id=19LEMLnNJfvAV7FqVmWxyFJXF63V8_AkH";

            string url_27 = "https://drive.google.com/uc?export=download&id=1ePiqZu5TQ-5L1gxoqLRBL6CTG4xiS6Y3";

            string url_28 = "https://drive.google.com/uc?export=download&id=1BWh7SgVxYJXo0vlSsyGDRgP0JSk2NBG0";

            string url_29 = "https://drive.google.com/uc?export=download&id=1gJ4nZUEuO5BKC_Gqs5QRAdkS__F_sO1j";

            string url_30 = "https://drive.google.com/uc?export=download&id=1bzFy2WiBRlEFvSHI9x_atAacyKy1VWlN";

            string url_31 = "https://drive.google.com/uc?export=download&id=1x2r3TlpCzAgHEW9fmFm0MH6t0T7yc_CK";

            string url_32 = "https://drive.google.com/uc?export=download&id=1G18ujEPJpn1C2_QxBKHE1FV60Kt-o9LO";

            string url_33 = "https://drive.google.com/uc?export=download&id=1zBvzuw6UA8OWfq-2u151QiTUE1gwjYpU";

            string url_34 = "https://drive.google.com/uc?export=download&id=1rva8A3cRXL5bIPXrp4WNVnGie56G-jo_";

            string url_35 = "https://drive.google.com/uc?export=download&id=1iTghg4iQyQ4PNjWOFva9C9h0COva4QIi";

            string url_36 = "https://drive.google.com/uc?export=download&id=1nMQT4lH_ksZkusOo2zUEW33sXiOq5fzy";

            string url_37 = "https://drive.google.com/uc?export=download&id=14Ywvoz8ILdz5dlO76dNcmPrmL7IHln7P";

            string url_38 = "https://drive.google.com/uc?export=download&id=1f0QL7EkFRV8QIUVlUUAQgfluEPiJDF38";

            string url_39 = "https://drive.google.com/uc?export=download&id=10pGKohWHDI1l7NyykGQEEVpVo1HzOR2N";

            string url_40 = "https://drive.google.com/uc?export=download&id=17k7Gymw5S7PrAm6ikPUpIZDQn7xDS5KR";

            string url_41 = "https://drive.google.com/uc?export=download&id=1kfiV_JpCszk55YmAoQvI16eP8AMEXOwE";

            string url_42 = "https://drive.google.com/uc?export=download&id=1oH5HnITcfyHTp__RB-QeuxG6_A9UeBPU";

            string url_43 = "https://drive.google.com/uc?export=download&id=1X3ltxP_OWzz8KAGyQt80or-_wYstkPGV";

            string url_44 = "https://drive.google.com/uc?export=download&id=1DUz07JyqN6QqbxmMlhbXiKd8KbH8zRNZ";

            string url_45 = "https://drive.google.com/uc?export=download&id=1Yhmlt_p4LfxxPe76n83oh6X92TXBdrtv";

            string url_46 = "https://drive.google.com/uc?export=download&id=1f_5kJaHk1HOR9J4CH9iLd1oFfgTmFRo_";

            string url_47 = "https://drive.google.com/uc?export=download&id=1uPJlr6oIqdOiwg4MdpgnFXSaHJ0kaboz";

            string url_48 = "https://drive.google.com/uc?export=download&id=1hMt4N1EetsHG3fzrsIOdHoeClAM0vhhz";

            string url_49 = "https://drive.google.com/uc?export=download&id=1d4aqm_JiB7Hgd3rB3BaLiwqq_KrbrJBd";
            string url_50 = "https://drive.google.com/uc?export=download&id=1LPpDlus5nSSpDiFzpS1iO-7OXRt8m4fK";

            string url_51 = "https://drive.google.com/uc?export=download&id=1aTtjPGyf0W9lCTerCHc5haLAEJUFpAdB";

            string url_52 = "https://drive.google.com/uc?export=download&id=1keoz_oyPAEbGtu3BOnVV_ZW-kZ6JtBJG";
            string url_53 = "https://drive.google.com/uc?export=download&id=10Q2ceokWk4qdjxnafscncmbzXTHuB6Kf";

            string url_54 = "https://drive.google.com/uc?export=download&id=1_ZfVzXvYNPoWEDi-Jph8pWvInYpoCBbT";

            string url_55 = "https://drive.google.com/uc?export=download&id=1aO8kArAJAj9nbo8oi7cVBgqPOyTdP0fk";

            string url_56 = "https://drive.google.com/uc?export=download&id=18GYORWYBUhd6WErSiHGoQdGmgP7QeYSc";

            string url_57 = "https://drive.google.com/uc?export=download&id=1mpt2T5aIHTBh1dHNqxgl-oYFmOQdwjX6";

            string url_58 = "https://drive.google.com/uc?export=download&id=1dEmg4jw4IpjMYGFj6NPZYMpfshCLY6go";

            string url_59 = "https://drive.google.com/uc?export=download&id=1hwyCnIGC566JLo5psjIn79_W8U1WzXs3";

            string url_60 = "https://drive.google.com/uc?export=download&id=1xgeuN8CJVfemesZ9A8WNL6caWXzgiEh7";

            string url_61 = "https://drive.google.com/uc?export=download&id=1O8QlHpZRIq8g3AMkfZn5F9934sp4zobW";

            string url_62 = "https://drive.google.com/uc?export=download&id=1AEs6RiufMx7Rnyuq80RPIjPVctFU_1yH";

            string url_63 = "https://drive.google.com/uc?export=download&id=1k1VWL3k_IRZv2NnrIMi5AIrXwiz8zV6A";

            string url_64 = "https://drive.google.com/uc?export=download&id=13oHxRelJsgudLkFnW_1jePAQ6ZhWea64";

            string url_65 = "https://drive.google.com/uc?export=download&id=1UqtIqB9pVwfH0af-pzmXnlmxKpkjnlUT";

            string url_66 = "https://drive.google.com/uc?export=download&id=13GT16Tk11vstEUZwu3PTXq7cGFmVbhWS";

            string url_67 = "https://drive.google.com/uc?export=download&id=1DktJ_D1KsN3XyrO4aq30Ci63AVvxSi6B";

            string url_68 = "https://drive.google.com/uc?export=download&id=1jYjZtV6upyRJT0Fv5QmLCxP4RHiqlDYI";

            string url_69 = "https://drive.google.com/uc?export=download&id=1FY9KEuYNqwBlHQ_o1MmW_zoteIy6t_6B";

            string url_70 = "https://drive.google.com/uc?export=download&id=11Vx7W2XFV1JYCP1t-oQ5cNPEc40xMSlA";

            string url_71 = "https://drive.google.com/uc?export=download&id=1Chb1N7DgF5fYPE7rD8vaJ7XcuvaBeRI_";

            string url_72 = "https://drive.google.com/uc?export=download&id=1J3QVHB00WlaM_42QshSnxLTly0sDwMJa";

            string url_73 = "https://drive.google.com/uc?export=download&id=1TNoMMKObOD9qieGoKtfnkxK1Hww8kx2-";

            string url_74 = "https://drive.google.com/uc?export=download&id=1MjqZ3S-fteo-lzolwYrOesbjWywForDt";

            string url_75 = "https://drive.google.com/uc?export=download&id=1RrtBksMZAita3xz1FB8sbLhfKVRDGz4r";

            string url_76 = "https://drive.google.com/uc?export=download&id=1C6dIxreaxr4hfrZd2swU_RzmhuU2C4_S";

            string url_77 = "https://drive.google.com/uc?export=download&id=1HCnG0zpIyp8j6jIDbDfSgeEX64dTnVb9";

            string url_78 = "https://drive.google.com/uc?export=download&id=1nbSvR2YsI5k98iai0El-3zdzZRBTGFbF";

            string url_79 = "https://drive.google.com/uc?export=download&id=1K0XHw2FR7Nree_7c6fD221bTBxgO8FCk";

            string url_80 = "https://drive.google.com/uc?export=download&id=1L6Wh8EFHEapzr74BFwSRbHSSAJID1izS";

            string url_81 = "https://drive.google.com/uc?export=download&id=1TZQVU6R3qgxLY7t7gIycif-gRHef9Jc3";
            string url_82 = "https://drive.google.com/uc?export=download&id=1YIo1yBdPnGUvNkEVdWSkmTBWafdHVPkL";

            string url_83 = "https://drive.google.com/uc?export=download&id=1Mfr2NyFDD9jKIsexkFv998CkBrs6RbGB";

            string url_84 = "https://drive.google.com/uc?export=download&id=1x9luuoBtm6UEsP2Ly_NU3eUIvJ8dYDdd";

            string url_85 = "https://drive.google.com/uc?export=download&id=1dkaUd7vgiXL4fIkluy1uaM2JHSkLkM3r";
            string url_86 = "https://drive.google.com/uc?export=download&id=1U8J-FVFEmPvbWjAVsGjdwr_ayDIdL7Qm";

            string url_87 = "https://drive.google.com/uc?export=download&id=17BsDSi20C-P_GPNoV7mg3hFNS5HJetP5";

            string url_88 = "https://drive.google.com/uc?export=download&id=10gl2wKdkZV2fnoHunJ3Anp14XVBCVGV9";

            string url_89 = "https://drive.google.com/uc?export=download&id=1LFN3vRAT4NO-wzglfu71MaON67pOTqtb";

            string url_90 = "https://drive.google.com/uc?export=download&id=1OP3ArpH-M-mKOFP1OC3jeXaQA_JekWaH";

            string url_91 = "https://drive.google.com/uc?export=download&id=1IHzflfOfA_ydIlIRizD7y2j71yxQp8Ge";

            string url_92 = "https://drive.google.com/uc?export=download&id=1LE0z4OaODiJ5cJQjK6mX_fXP4ROKlYxR";

            string url_93 = "https://drive.google.com/uc?export=download&id=1HZ0NU_OpVsBODfr4zOJLp9hqeSnoT1lG";
            string url_94 = "https://drive.google.com/uc?export=download&id=1sRUw8FY5Io2qqRJZOIhdN3VwdRpi2Hk9";

            string url_95 = "https://drive.google.com/uc?export=download&id=1rWmzcjJvrQWiqS2umn7pmcEE-3CX0Kw1";

            string url_96 = "https://drive.google.com/uc?export=download&id=1tH-rbdWXyPZRcg7wH4Zbb-98h7R6oYI4";

            string url_97 = "https://drive.google.com/uc?export=download&id=1JOYeSQ5lkhTzojFViFagDm4ReRLZUekU";
            string url_98 = "https://drive.google.com/uc?export=download&id=1rkBNL5M3fg2DBw_j5E7vwpfIE7UoOqOf";
            string url_99 = "https://drive.google.com/uc?export=download&id=1Rh3aUx7c9pKiJkVPRN0PoEwWeFZRl7Ag";
            string url_100 = "https://drive.google.com/uc?export=download&id=1ACDKm1a5ll-s_9aVs-7IWsDFhF7Ijv-D";
            string url_101 = "https://drive.google.com/uc?export=download&id=1MOTJSpUj46kLL8c8Fje4USgIJTYAyYR9";

            string url_102 = "https://drive.google.com/uc?export=download&id=1BkAPFILlasULUStmljPqF0asyb0p8ypR";
            string url_103 = "https://drive.google.com/uc?export=download&id=1TG9FmRiHp7LVEquVsS_8-7NZ2TStyTlC";

            string url_104 = "https://drive.google.com/uc?export=download&id=1a04TNbtnnEpzd9gpBG5dFK7mgwHgFEFQ";

            string url_105 = "https://drive.google.com/uc?export=download&id=1qx30TmYVUNpIKUL8L9OeoLmdIbowUx-3";
            string url_106 = "https://drive.google.com/uc?export=download&id=1_90FzfAHYHDBug5qPpTwSlN5tdU8PcKH";

            string url_107 = "https://drive.google.com/uc?export=download&id=1k877XPPhqv3D-rXI5d1ZseQMr_R9t5rZ";

            string url_108 = "https://drive.google.com/uc?export=download&id=17AYK4FPvtu64NA7w5nO9mwg3AcmidZ4a";
            string url_109 = "https://drive.google.com/uc?export=download&id=1P6ZQZfcZ7BTTXO1qjdgDIketiC6WfrOe";
            string url_110 = "https://drive.google.com/uc?export=download&id=1kVrSrDzV8-n60Zgv7PhvK260xw42sYbu";
            string url_111 = "https://drive.google.com/uc?export=download&id=15CX9V74L0Wsv1Gi5oZj-InIuX5WokOAv";
            string url_112 = "https://drive.google.com/uc?export=download&id=1xZho_1dz2aKOROxMqTmH796ZhC-L2FYD";
            string url_113 = "https://drive.google.com/uc?export=download&id=1L9ooWwYBSalT67-peoocTPoVXLpZHcSk";*/
        }

        public List<ExerciseModel> ExercisesForDayServise(int dayId)   // он асинхронный должен быть? 
        {
            /*if (dayId == 1)
                GetVideoForDay(array: new int[] { 1, 2, 3, 0, 4, 5 });

            if (dayId == 2)
                GetVideoForDay(array: new int[] { 6, 7, 1, 0, 8, 2 });

            if (dayId == 3)
                GetVideoForDay(array: new int[] { 9, 10, 13, 0, 14, 15, 16 });

            if (dayId == 4)
                GetVideoForDay(array: new int[] { 18, 19, 11, 0, 20, 21, 2 });

            if (dayId == 5)
                GetVideoForDay(array: new int[] { 22, 24, 13, 28, 0, 18, 29, 13 });

            if (dayId == 6)
                GetVideoForDay(array: new int[] { 32, 23, 0, 35, 34, 36, 0, 33, 28 });

            if (dayId == 7)
                GetVideoForDay(array: new int[] { 37, 35, 41, 0, 17, 40, 0, 31, 25, 38});

            if (dayId == 8)
                GetVideoForDay(array: new int[] { 39, 27, 30, 0, 33, 17, 0, 26, 42, 43 });

            if (dayId == 9)
                GetVideoForDay(array: new int[] { 44, 45, 46, 0, 47, 48, 43, 0, 39, 49, 50});

            if (dayId == 10)
                GetVideoForDay(array: new int[] { 51, 55,  53,  0,   54,  45,  56,  0,   57,  47,  58});

            if (dayId == 11)
                GetVideoForDay(array: new int[] { 52, 62, 67, 0, 59, 68, 0, 60, 69, 64, 0, 61, 63});

            if (dayId == 12)
                GetVideoForDay(array: new int[] { 70, 72, 65, 0, 71, 73, 0, 69, 74, 76, 0, 59, 75});

            if (dayId == 13)
                GetVideoForDay(array: new int[] { 66, 79,  84, 0,  76, 80, 83, 0, 77, 81, 82, 0, 72, 78 });

            if (dayId == 14)
                GetVideoForDay(array: new int[] { 85, 86, 82, 0, 87,  90,  91,  0, 88,  93, 92,  0, 81,  89 });

            if (dayId == 15)
                GetVideoForDay(array: new int[] { 92, 94, 100, 0, 88, 95, 96, 0, 97, 102, 101, 0, 98, 99, 93 });

            if (dayId == 16)
                GetVideoForDay(array: new int[] { 103, 95, 96, 0, 100, 104, 0, 105, 106, 107, 0, 97, 110, 0, 108, 109 });

            if (dayId == 17)
                GetVideoForDay(array: new int[] {111,112,113,0,95,96,0,1,32,15,0,108,109,0,17,20,29 });

            if (dayId == 18)
                GetVideoForDay(array: new int[] {72,53,3,0,97,28,0,113,14,17,0,94,65,0,93,70,11});

            if (dayId == 19)
                GetVideoForDay(array: new int[] {63,41,14,0,53,66,0,80,8,94,0,18,27,81,0,86,19,70});

            if (dayId == 20)
                GetVideoForDay(array: new int[] {2,38,81,0,73,50,0,97,54,67,0,70,35,41,0,69,40,53 });

            if (dayId == 21)
                GetVideoForDay(array: new int[] {4,48,67,0,41,62,16,0,50,25,90,0,81,51,0,69,56,0,68,99});

            if (dayId == 22)
                GetVideoForDay(array: new int[] {5,22,51,0,84,67,97,0,36,111,112,0,108,109,0,95,96,0,52,41});

            if (dayId == 23)
                GetVideoForDay(array: new int[] {97,113,52,0,22,6,94,0,79,87,39,0,25,106,0,107,58,0,26,56});

            if (dayId == 24)
                GetVideoForDay(array: new int[] {94,64,101,0,82,55,102,0,106,42,98,0,22,7,0,21,44,0,113,83 });

            if (dayId == 25)
                GetVideoForDay(array: new int[] {42,110,12,0,113,24,92,0,105,43,101,0,9,100,0,78,76,0,89,21});

            if (dayId == 26)
                GetVideoForDay(array: new int[] {10,60,105,0,34,61,92,0,12,74,33,0,76,104,0,49,77,0,85,47});

            if (dayId == 27)
                GetVideoForDay(array: new int[] {13,31,74,0,88,71,30,0,104,59,103,0,46,37,0,60,75,0,91,33});

            if (dayId == 28)
                GetVideoForDay(array: new int[] {23,57,45,0,37,1,65,0,105,14,88,0,90,91,0,43,50,0,62,13});

            if (dayId == 29)
                GetVideoForDay(array: new int[] {43,17,39,0,88,31,106,0,76,46,65,0,62,25,0,92,73,0,86,85});

            if (dayId == 30)
                GetVideoForDay(array: new int[] {2,63,28,0,21,113,42,0,35,77,10,0,69,61,0,102,104,0,11,101});*/

            Console.WriteLine($"Метод ExercisesForDayServise вызван!");
            _logger.LogInformation($"Метод ExercisesForDayServise вызван!");

            try
            {
                var exercises = new List<ExerciseModel>();

                int[][] exercisePlans = new int[][]
                {
                new int[] { },
                new int[] { 1, 2, 3, 0, 4, 5 },
                new int[] { 6, 7, 1, 0, 8, 2 },
                new int[] { 9, 10, 13, 0, 14, 15, 16 },
                new int[] { 18, 19, 11, 0, 20, 21, 2 },
                new int[] { 22, 24, 13, 28, 0, 18, 29, 13 },
                new int[] { 32, 23, 0, 35, 34, 36, 0, 33, 28 },
                new int[] { 37, 35, 41, 0, 17, 40, 0, 31, 25, 38 },
                new int[] { 39, 27, 30, 0, 33, 17, 0, 26, 42, 43 },
                new int[] { 44, 45, 46, 0, 47, 48, 43, 0, 39, 49, 50 },
                new int[] { 51, 55, 53, 0, 54, 45, 56, 0, 57, 47, 58 },
                new int[] { 52, 62, 67, 0, 59, 68, 0, 60, 69, 64, 0, 61, 63 },
                new int[] { 70, 72, 65, 0, 71, 73, 0, 69, 74, 76, 0, 59, 75 },
                new int[] { 66, 79, 84, 0, 76, 80, 83, 0, 77, 81, 82, 0, 72, 78 },
                new int[] { 85, 86, 82, 0, 87, 90, 91, 0, 88, 93, 92, 0, 81, 89 },
                new int[] { 92, 94, 100, 0, 88, 95, 96, 0, 97, 102, 101, 0, 98, 99, 93 },
                new int[] { 103, 95, 96, 0, 100, 104, 0, 105, 106, 107, 0, 97, 110, 0, 108, 109 },
                new int[] { 111, 112, 113, 0, 95, 96, 0, 1, 32, 15, 0, 108, 109, 0, 17, 20, 29 },
                new int[] { 72, 53, 3, 0, 97, 28, 0, 113, 14, 17, 0, 94, 65, 0, 93, 70, 11 },
                new int[] { 63, 41, 14, 0, 53, 66, 0, 80, 8, 94, 0, 18, 27, 81, 0, 86, 19, 70 },
                new int[] { 2, 38, 81, 0, 73, 50, 0, 97, 54, 67, 0, 70, 35, 41, 0, 69, 40, 53 },
                new int[] { 4, 48, 67, 0, 41, 62, 16, 0, 50, 25, 90, 0, 81, 51, 0, 69, 56, 0, 68, 99 },
                new int[] { 5, 22, 51, 0, 84, 67, 97, 0, 36, 111, 112, 0, 108, 109, 0, 95, 96, 0, 52, 41 },
                new int[] { 97, 113, 52, 0, 22, 6, 94, 0, 79, 87, 39, 0, 25, 106, 0, 107, 58, 0, 26, 56 },
                new int[] { 94, 64, 101, 0, 82, 55, 102, 0, 106, 42, 98, 0, 22, 7, 0, 21, 44, 0, 113, 83 },
                new int[] { 42, 110, 12, 0, 113, 24, 92, 0, 105, 43, 101, 0, 9, 100, 0, 78, 76, 0, 89, 21 },
                new int[] { 10, 60, 105, 0, 34, 61, 92, 0, 12, 74, 33, 0, 76, 104, 0, 49, 77, 0, 85, 47 },
                new int[] { 13, 31, 74, 0, 88, 71, 30, 0, 104, 59, 103, 0, 46, 37, 0, 60, 75, 0, 91, 33 },
                new int[] { 23, 57, 45, 0, 37, 1, 65, 0, 105, 14, 88, 0, 90, 91, 0, 43, 50, 0, 62, 13 },
                new int[] { 43, 17, 39, 0, 88, 31, 106, 0, 76, 46, 65, 0, 62, 25, 0, 92, 73, 0, 86, 85 },
                new int[] { 2, 63, 28, 0, 21, 113, 42, 0, 35, 77, 10, 0, 69, 61, 0, 102, 104, 0, 11, 101 },
                new int[] { }
                };

                if (dayId >= 1 && dayId < exercisePlans.Length)
                {
                    exercises = GetVideoForDay(array: exercisePlans[dayId]);
                }
                return exercises;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка в методе ExercisesForDayServise: {ex.Message}");
                _logger.LogError($"Ошибка в методе ExercisesForDayServise: {ex.Message}");
                return null;
            }
        }


        public List<ExerciseModel> GetVideoForDay(int[] array)
        {
            Console.WriteLine($"Метод GetVideoForDay вызван!");
            _logger.LogInformation($"Метод GetVideoForDay вызван!");

            try
            {
                var exercises = new List<ExerciseModel>();

                for (int i = 0; i < array.Length; i++)
                {
                    int videoIndex = array[i];

                    string resourceKey = $"{videoIndex}_name";
                    //string resourceKey2 = $"des_{videoIndex}";
                    string nameFromResources = Resources.ResourceManager.GetString(resourceKey) ?? $"Упражнение {videoIndex}";
                    //string descriptionFromResources = Resources.ResourceManager.GetString(resourceKey2) ?? $"Описание упражнения {videoIndex}";

                    exercises.Add(new ExerciseModel
                    {
                        Id = i,
                        Name = nameFromResources,
                        Description = $"ДДДДУУe", //descriptionFromResources,
                        VideoURL = $"/MyVideos/video{videoIndex}.mp4",
                        DurationSeconds = 30
                    });
                }

                return exercises;
            }
            catch (Exception ex)
            {
                _logger.LogError("Что то пошло не так. Метод GetVideoForDay", ex.ToString());
                Console.WriteLine("Что то пошло не так. Метод GetVideoForDay" + ex.ToString());
                return null;

            }
        }

    }
}
