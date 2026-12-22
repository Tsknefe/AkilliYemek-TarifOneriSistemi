using AkilliYemekTarifOneriSistemi.Domain;

namespace AkilliYemekTarifOneriSistemi.Art
{
    /// Malzemelerin tepeden görünen çizimleri. Hepsi 0,0 merkezli ve yaklaşık 48x48 birimdir.
    public static class Sprites
    {
        private static string Coin(string rim, string flesh, string inner, string extra = "") =>
            $"<circle r='20' fill='{rim}'/><circle r='17' fill='{flesh}'/><circle r='10' fill='{inner}'/>{extra}";

        private static string Around(int n, double r, Func<int, string> draw, double offset = 0) =>
            string.Concat(Enumerable.Range(0, n).Select(i =>
            {
                var a = offset + 360.0 * i / n;
                return $"<g transform='rotate({N(a)}) translate(0 {N(-r)})'>{draw(i)}</g>";
            }));

        private static string Ring(string dark, string light) =>
            $"<path d='M0-20C9-24 20-17 19-6C26 4 18 19 6 18C-3 24-18 18-18 7C-26-3-18-19-6-18C-4-19-2-20 0-20Z' fill='{dark}'/>"
            + $"<path d='M0-14C6-17 14-12 13-4C18 3 13 13 4 12C-2 17-13 13-12 5C-18-2-13-13-5-12C-3-13-2-14 0-14Z' fill='{light}'/>"
            + "<path d='M-3-9L0 0L10 4M0 0L-9 6' stroke='#fff' stroke-opacity='.55' stroke-width='3' fill='none' stroke-linecap='round'/>";

        private static string Leaf(string dark, string light) =>
            $"<path d='M0 22C-20 12-19-12 0-24C19-12 20 12 0 22Z' fill='{dark}'/><path d='M0 22C-4 8-4-10 0-24C19-12 20 12 0 22Z' fill='{light}'/>"
            + $"<path d='M0 24V-18M0-4L9-11M0 6L11-1M0-4L-9-11M0 6L-11-1' stroke='{dark}' stroke-width='1.8' fill='none' stroke-linecap='round'/>";

        private static string Chunk(string dark, string mid, string light) =>
            $"<path d='M-19-6C-17-18-2-21 9-17C20-13 23 0 17 10C11 20-6 21-14 14C-21 9-21 1-19-6Z' fill='{dark}'/>"
            + $"<path d='M-16-8C-13-17-1-18 8-15C17-11 19-1 14 6C8 14-5 15-12 9C-18 4-18-3-16-8Z' fill='{mid}'/>"
            + $"<path d='M-10-9C-5-13 3-12 7-10M-7-2C-1-5 6-4 10-1' stroke='{light}' stroke-width='3.2' stroke-linecap='round' fill='none'/>";

        private static string Nut(string dark, string mid, string light) =>
            $"<circle r='13' fill='{dark}'/><circle cx='-1' cy='-1.5' r='11' fill='{mid}'/><path d='M-6-6C-4-9 1-9 3-8' stroke='{light}' stroke-width='3' stroke-linecap='round' fill='none'/>";

        private static string Cube(string side, string top, string light) =>
            $"<rect x='-15' y='-13' width='31' height='30' rx='5' fill='{side}'/><rect x='-16' y='-17' width='31' height='29' rx='5' fill='{top}'/><path d='M-10-11H4' stroke='{light}' stroke-width='3.5' stroke-linecap='round'/>";

        private static string Jar(string body, string label, string lid) =>
            $"<rect x='-15' y='-14' width='30' height='36' rx='7' fill='{body}'/><rect x='-12' y='-22' width='24' height='9' rx='3' fill='{lid}'/><rect x='-15' y='-3' width='30' height='14' fill='{label}'/><path d='M-10-9V-6' stroke='#fff' stroke-opacity='.7' stroke-width='3' stroke-linecap='round'/>";

        private static string Bottle(string liquid, string cap) =>
            $"<path d='M-5-22H5V-12C12-7 12-2 12 4V18Q12 23 7 23H-7Q-12 23-12 18V4C-12-2-12-7-5-12Z' fill='{liquid}'/><rect x='-6' y='-24' width='12' height='7' rx='2' fill='{cap}'/><path d='M-7 2V14' stroke='#fff' stroke-opacity='.6' stroke-width='3.2' stroke-linecap='round'/>";

        private static string Pile(string dark, string light) =>
            $"<path d='M-22 14C-18-4-8-16 0-16S18-4 22 14C14 20-14 20-22 14Z' fill='{dark}'/><path d='M-14 8C-10-4-5-12 0-12S6-8 8-3C0-2-8 2-14 8Z' fill='{light}'/>";

        private static readonly Dictionary<string, string> Svg = new()
        {
            ["domates"] = "<circle r='21' fill='#c5281a'/><circle r='18' fill='#ee5138'/>"
                + Around(6, 10, _ => "<path d='M0-6C5-5 6 3 0 6C-6 3-5-5 0-6Z' fill='#c93220'/><ellipse cx='-1.6' cy='-1' rx='1.2' ry='2' fill='#ffd27a'/><ellipse cx='1.8' cy='1' rx='1.2' ry='2' fill='#ffd27a'/>")
                + "<circle r='3.4' fill='#ffb39e'/>",
            ["kiraz"] = "<circle r='13' fill='#c5281a'/><circle cx='-1' cy='-1' r='11.5' fill='#ea4630'/><path d='M-6-5C-4-8 0-9 3-8' stroke='#ffc0b0' stroke-width='3' stroke-linecap='round' fill='none'/>",
            ["yumurta"] = "<path d='M-21-4C-24-17-7-25 5-20C17-20 26-7 20 4C22 17 7 24-4 19C-17 23-26 9-21-4Z' fill='#e8e4dc'/><path d='M-19-5C-21-16-6-22 5-18C15-18 23-7 18 3C19 14 6 20-4 16C-15 19-23 8-19-5Z' fill='#fff'/><circle r='9.5' fill='#f09a14'/><circle cx='-.6' cy='-.8' r='8.4' fill='#ffb52b'/><path d='M-5-4C-3-6 0-7 2-6' stroke='#fff3cf' stroke-width='2.6' stroke-linecap='round' fill='none'/>",
            ["biber"] = Ring("#3f7d2a", "#8cc152"),
            ["kapya"] = Ring("#b3221a", "#f0614a"),
            ["ispanak"] = Leaf("#2f6b2c", "#4e9440"),
            ["marul"] = "<path d='M0 23C-9 20-22 14-19 3C-26-6-15-13-14-17C-9-26 0-21 3-24C12-25 14-14 19-11C25-3 18 3 20 8C17 19 8 20 0 23Z' fill='#6fae3c'/><path d='M0 21C-6 17-15 10-13 2C-17-6-9-10-8-14C-4-19 1-16 4-18C9-17 10-10 13-8C17-2 12 3 13 7C11 15 5 17 0 21Z' fill='#a6d468'/><path d='M0 20C-1 8 0-4 3-14M0 8L-8 1M1 1L9-5' stroke='#eaf7d0' stroke-width='2.4' fill='none' stroke-linecap='round'/>",
            ["maydanoz"] = "<path d='M0 20V-2' stroke='#3c7a2b' stroke-width='2.4' stroke-linecap='round'/><path d='M0 4C-13 7-16-3-10-7C-13-16-4-20 0-13C4-20 13-16 10-7C16-3 13 7 0 4Z' fill='#4c9a35'/><path d='M0 3V-9M0-1L-7-5M0-1L7-5' stroke='#9ad06f' stroke-width='1.6' stroke-linecap='round'/>",
            ["dereotu"] = "<path d='M0 22V-20M0-14L-7-21M0-14L7-21M0-6L-11-15M0-6L11-15M0 3L-13-6M0 3L13-6M0 12L-10 4M0 12L10 4' stroke='#4b8f3a' stroke-width='2.4' fill='none' stroke-linecap='round'/>",
            ["nohut"] = "<path d='M-12 1C-13-8-5-13 2-12C10-13 14-5 12 2C11 10 2 14-4 11C-10 10-12 6-12 1Z' fill='#cd9238'/><path d='M-11-1C-11-8-4-12 2-11C9-11 12-5 11 1C9 8 1 11-4 9C-9 8-11 4-11-1Z' fill='#efbf69'/><path d='M3-11L1-6' stroke='#b97a25' stroke-width='2' stroke-linecap='round'/><path d='M-7-3C-6-6-4-7-2-7' stroke='#fff0c9' stroke-width='2.6' stroke-linecap='round' fill='none'/>",
            ["fasulye"] = "<path d='M-14-2C-14-11-4-13 0-8C4-13 15-11 14-1C13 10 4 11 0 11S-14 9-14-2Z' fill='#d9b98a'/><path d='M-12-3C-12-10-4-11 0-6C4-11 13-9 12-2C11 7 4 8 0 8S-12 6-12-3Z' fill='#faeacb'/><path d='M-8-4C-7-6-5-6-4-6' stroke='#fff' stroke-width='2.6' stroke-linecap='round'/>",
            ["mercimek"] = Around(7, 12, i => $"<ellipse rx='7' ry='6' fill='{(i % 2 == 0 ? "#e2711d" : "#f28c38")}'/><path d='M-3-1C-2-3 0-3 1-3' stroke='#ffd1a1' stroke-width='1.8' stroke-linecap='round' fill='none'/>") + "<ellipse rx='7' ry='6' fill='#f59b4c'/>",
            ["bezelye"] = "<circle r='11' fill='#4b8a2c'/><circle cx='-.8' cy='-1' r='9.6' fill='#7dbb45'/><path d='M-5-4C-4-6-1-7 1-6' stroke='#d8f2b4' stroke-width='2.6' stroke-linecap='round' fill='none'/>",
            ["misir"] = "<path d='M-9-9C-4-13 5-13 9-9C12 0 7 11 0 12C-7 11-12 0-9-9Z' fill='#e59f12'/><path d='M-7-8C-3-11 4-11 7-8C9-1 5 8 0 9C-5 8-9-1-7-8Z' fill='#ffcb3d'/><path d='M-3-6H2' stroke='#fff2b8' stroke-width='2.6' stroke-linecap='round'/>",
            ["penne"] = "<rect x='-22' y='-8' width='44' height='16' rx='7' fill='#dfa63e'/><rect x='-22' y='-8' width='44' height='12' rx='6' fill='#f8d179'/><path d='M-13-4H12M-13 1H12' stroke='#e2ae49' stroke-width='1.6' stroke-linecap='round'/><ellipse cx='17' rx='4.6' ry='7' fill='#c0862a'/>",
            ["tavuk"] = Chunk("#b9722a", "#e5a04c", "#fbd08e"),
            ["et"] = Chunk("#5a2a18", "#8a4628", "#c27b52"),
            ["but"] = "<g transform='translate(-4 -4)scale(.84)'><path d='M8 10L27 29' stroke='#c9a877' stroke-width='11' stroke-linecap='round'/><circle cx='30' cy='25' r='6' fill='#c9a877'/><circle cx='24' cy='31' r='6' fill='#c9a877'/><path d='M8 10L27 29' stroke='#fff3dc' stroke-width='7.5' stroke-linecap='round'/><circle cx='30' cy='25' r='4.300' fill='#fff8ea'/><circle cx='24' cy='31' r='4.300' fill='#fff8ea'/><path d='M-19-10C-17-22 0-24 9-14C17-5 19 6 12 13C5 19-6 15-13 8C-19 3-21-3-19-10Z' fill='#a85a1f'/><path d='M-16-11C-13-19 0-20 7-12C14-4 14 4 9 9C3 13-6 10-11 4C-16-1-18-6-16-11Z' fill='#db8b37'/><path d='M-10-11C-6-15 0-14 3-11' stroke='#ffd08a' stroke-width='3.6' stroke-linecap='round' fill='none'/></g>",
            ["kiyma"] = "<circle cx='-9' cy='-6' r='8' fill='#6e3820'/><circle cx='7' cy='-9' r='7' fill='#85472a'/><circle cx='10' cy='6' r='8' fill='#6e3820'/><circle cx='-5' cy='9' r='8' fill='#93512f'/><circle cx='1' cy='-1' r='7' fill='#a5603a'/>",
            ["sucuk"] = "<circle r='20' fill='#7e1a12'/><circle r='17.500' fill='#b83323'/><circle cx='-7' cy='-6' r='3' fill='#f2a68e'/><circle cx='6' cy='-9' r='2.400' fill='#f2a68e'/><circle cx='9' cy='4' r='3.200' fill='#f2a68e'/><circle cx='-3' cy='7' r='2.800' fill='#f2a68e'/><circle cx='-11' cy='4' r='2' fill='#f2a68e'/><circle cx='1' cy='-1' r='2' fill='#f2a68e'/>",
            ["somon"] = "<path d='M-23-3C-20-15 8-19 22-9C25-3 24 6 20 11C6 18-18 15-23 6Z' fill='#d65a36'/><path d='M-21-4C-18-13 8-16 20-8C22-3 21 3 18 7C5 13-16 11-21 4Z' fill='#fb8b63'/><path d='M-12-9C-8-3-8 3-12 8M-2-12C2-4 2 4-2 10M9-11C12-4 12 2 9 9' stroke='#ffd3bd' stroke-width='2.800' fill='none' stroke-linecap='round'/>",
            ["brokoli"] = "<path d='M-6 4H6L9 22H-9Z' fill='#9cc566'/><circle cx='-12' cy='-1' r='10' fill='#33752c'/><circle cx='12' cy='-1' r='10' fill='#33752c'/><circle cx='-5' cy='-12' r='10' fill='#418a36'/><circle cx='7' cy='-12' r='9' fill='#3b8132'/><circle cy='-2' r='10' fill='#55a144'/><path d='M-13-4H-12M-6-15H-5M6-15H7M0-6H1M11-4H12M3 0H4' stroke='#a4db84' stroke-width='3' stroke-linecap='round'/>",
            ["limon"] = "<circle r='20' fill='#efb414'/><circle r='17.500' fill='#fffbe3'/>" + Around(8, 9.5, _ => "<path d='M-5-5.500C-2-7 2-7 5-5.500L.500 7H-.500Z' fill='#ffd84a'/>"),
            ["portakal"] = "<circle r='20' fill='#ec7a10'/><circle r='17.500' fill='#fff1dc'/>" + Around(8, 9.5, _ => "<path d='M-5-5.500C-2-7 2-7 5-5.500L.500 7H-.500Z' fill='#ff9f3a'/>"),
            ["mantar"] = "<path d='M-21-1C-21-15-10-21 0-21S21-15 21-1C21 5 12 6 8 5L6 18C5 23-5 23-6 18L-8 5C-12 6-21 5-21-1Z' fill='#c3a07a'/><path d='M-18-2C-18-13-9-18 0-18S18-13 18-2C15 2 9 2 5 1L4 17C3 20-3 20-4 17L-5 1C-9 2-15 2-18-2Z' fill='#f7e9d3'/><path d='M-10-3C-6-8 6-8 10-3' stroke='#b08a62' stroke-width='3' stroke-linecap='round' fill='none'/>",
            ["havuc"] = Coin("#d9600d", "#f5852a", "#ffa552", Around(8, 13.5, _ => "<path d='M0-2V2' stroke='#ffc58a' stroke-width='2' stroke-linecap='round'/>")),
            ["patates"] = "<path d='M-20-7C-13-17 10-17 19-8C23-2 21 8 14 13C2 18-14 16-19 9C-23 3-23-2-20-7Z' fill='#c48a2b'/><path d='M-17-7C-10-14 9-14 16-7C19-2 17 5 12 9C2 13-12 12-16 6C-19 2-19-3-17-7Z' fill='#f6cd6f'/><path d='M-9-7C-4-10 4-10 8-8' stroke='#fff0c0' stroke-width='3.200' stroke-linecap='round' fill='none'/>",
            ["salatalik"] = Coin("#3c7c2f", "#cfe9a6", "#e9f6cf", Around(7, 7, _ => "<ellipse rx='1.500' ry='3' fill='#a9cf77'/>")),
            ["kabak"] = Coin("#4c8c33", "#eaf0bd", "#f7f8dc", Around(6, 7.5, _ => "<ellipse rx='1.600' ry='3.200' fill='#cfd68c'/>")),
            ["patlican"] = Coin("#4b2150", "#efe0bd", "#f8efd6", Around(9, 9, _ => "<ellipse rx='1.300' ry='2.600' fill='#c0a36c'/>")),
            ["sogan"] = "<circle r='20' fill='#8f3f74'/><circle r='17.500' fill='#f7e6f0'/><circle r='13.500' fill='#c983ad'/><circle r='11.500' fill='#fdf3f8'/><circle r='7' fill='#c983ad'/><circle r='5' fill='#fdf3f8'/>",
            ["tazesogan"] = "<path d='M-5 22C-8 6-9-8-14-21M0 22C0 6 1-8 0-23M5 22C8 6 9-8 14-20' stroke='#4e9440' stroke-width='5' fill='none' stroke-linecap='round'/><path d='M-6 14H6L4 23H-4Z' fill='#f3f7e6'/>",
            ["sarimsak"] = "<path d='M0-22C3-14 19-8 18 7C17 19 6 21 0 21S-17 19-18 7C-19-8-3-14 0-22Z' fill='#d8cfc0'/><path d='M0-19C2-13 16-7 15 6C14 16 5 18 0 18S-14 16-15 6C-16-7-2-13 0-19Z' fill='#fffaf0'/><path d='M0-12C-6-2-6 8-3 17M0-12C6-2 6 8 3 17' stroke='#dcc9d6' stroke-width='2' fill='none'/>",
            ["avokado"] = "<path d='M0-23C9-22 11-11 15-3C22 11 12 22 0 22S-22 11-15-3C-11-11-9-22 0-23Z' fill='#33602a'/><path d='M0-19C7-18 8-9 12-2C18 9 10 18 0 18S-18 9-12-2C-8-9-7-18 0-19Z' fill='#d9e88a'/><circle cy='6' r='8.500' fill='#7b4a24'/><path d='M-4 3C-3 1-1 0 1 0' stroke='#d39a63' stroke-width='2.800' stroke-linecap='round' fill='none'/>",
            ["ceviz"] = "<path d='M0-16C6-21 16-17 16-9C21-4 19 5 15 8C13 17 3 18 0 14C-3 18-13 17-15 8C-19 5-21-4-16-9C-16-17-6-21 0-16Z' fill='#a2672f'/><path d='M0-13V12M-5-12C-12-10-6-4-12-3C-16 0-8 3-11 7M5-12C12-10 6-4 12-3C16 0 8 3 11 7' stroke='#e0ae74' stroke-width='3.400' fill='none' stroke-linecap='round'/>",
            ["findik"] = Nut("#7f4a1d", "#b87333", "#edbd86"),
            ["badem"] = "<path d='M0-22C13-10 14 10 0 21C-14 10-13-10 0-22Z' fill='#9a5b28'/><path d='M0-18C9-8 10 8 0 17C-10 8-9-8 0-18Z' fill='#c98647'/><path d='M0-12V11M-5-4V5M5-4V5' stroke='#f0c391' stroke-width='1.800' stroke-linecap='round'/>",
            ["camfistigi"] = "<path d='M0-13C7-6 7 8 0 12C-7 8-7-6 0-13Z' fill='#e2bd7c'/><path d='M-1-9C3-4 3 5-1 8C-5 5-5-4-1-9Z' fill='#fdeec9'/>",
            ["peynir"] = Cube("#d9d2bd", "#fffdf4", "#fff"),
            ["tofu"] = Cube("#d3b377", "#fbeccb", "#fff"),
            ["kasar"] = "<path d='M-22 9L14-18Q22-14 22-4L22 12Q0 20-22 9Z' fill='#e09a17'/><path d='M-22 9L14-18Q22-14 22-4Z' fill='#ffd257'/><circle cx='11' cy='6' r='3.600' fill='#c67f0c'/><circle cx='-4' cy='9' r='2.600' fill='#c67f0c'/><circle cx='9' cy='-9' r='3' fill='#f0b52e'/>",
            ["muz"] = Coin("#e8c13e", "#fff3bf", "#ffe88f", Around(3, 4, _ => "<circle r='1.600' fill='#a9802a'/>")),
            ["elma"] = "<path d='M0-13C6-21 21-18 20-2C19 13 9 22 0 19C-9 22-19 13-20-2C-21-18-6-21 0-13Z' fill='#c5281a'/><path d='M0-10C5-16 17-14 16-2C15 10 7 18 0 15C-7 18-15 10-16-2C-17-14-5-16 0-10Z' fill='#fff6dc'/><path d='M0-4C5-2 5 6 0 9C-5 6-5-2 0-4Z' fill='#ecd9a4'/><ellipse cx='-1.500' cy='2' rx='1.500' ry='2.800' fill='#69401c'/><path d='M0-13C0-18 2-21 5-23' stroke='#69401c' stroke-width='3' stroke-linecap='round' fill='none'/>",
            ["ekmek"] = "<path d='M-19-6C-25-17-12-22 0-21S25-17 19-6V16Q19 21 14 21H-14Q-19 21-19 16Z' fill='#b06a25'/><path d='M-15-7C-20-15-10-18 0-17S20-15 15-7V13Q15 17 11 17H-11Q-15 17-15 13Z' fill='#f7d9a0'/><path d='M-7-8H-6M4-10H5M-3 0H-2M8-1H9M-8 8H-7M3 9H4' stroke='#dfb26c' stroke-width='3.400' stroke-linecap='round'/>",
            ["enginar"] = Around(8, 12, i => $"<path d='M0-11C8-5 8 6 0 10C-8 6-8-5 0-11Z' fill='{(i % 2 == 0 ? "#7f9c4c" : "#96b25c")}'/>") + Around(6, 6, _ => "<path d='M0-8C6-3 6 4 0 7C-6 4-6-3 0-8Z' fill='#bccf82'/>") + "<circle r='5.500' fill='#e8eebf'/>",
            ["pirinc"] = Around(9, 13, i => $"<ellipse rx='3' ry='7' transform='rotate({i * 47})' fill='#fff'/><ellipse cx='1' rx='1.200' ry='5' transform='rotate({i * 47})' fill='#e3dac6'/>") + Around(4, 4, i => $"<ellipse rx='3' ry='7' transform='rotate({i * 71})' fill='#fffdf6'/>"),
            ["bulgur"] = Around(12, 14, i => $"<rect x='-4' y='-3' width='8' height='7' rx='2.500' transform='rotate({i * 37})' fill='{(i % 2 == 0 ? "#c98a35" : "#e6b05a")}'/>") + Around(7, 6, i => $"<rect x='-4' y='-3' width='8' height='7' rx='2.500' transform='rotate({i * 53})' fill='{(i % 2 == 0 ? "#dca04a" : "#f3c981")}'/>"),
            ["yulaf"] = Around(8, 13, i => $"<ellipse rx='7' ry='5' transform='rotate({i * 41})' fill='{(i % 2 == 0 ? "#d8b27a" : "#ecd0a0")}'/><path d='M-3 0H3' transform='rotate({i * 41})' stroke='#b88d52' stroke-width='1.400'/>") + "<ellipse rx='8' ry='6' fill='#f5e0b9'/><path d='M-4 0H4' stroke='#b88d52' stroke-width='1.400'/>",
            ["zeytin"] = "<ellipse rx='12' ry='14' fill='#2c2136'/><ellipse cx='-1' cy='-1' rx='10' ry='12' fill='#47355a'/><path d='M-5-6C-4-8-2-9 0-9' stroke='#b7a4cb' stroke-width='3' stroke-linecap='round' fill='none'/>",
            ["tarcin"] = "<g transform='rotate(-28)'><rect x='-22' y='-10' width='44' height='9' rx='4.500' fill='#8b4a1f'/><rect x='-22' y='0' width='44' height='9' rx='4.500' fill='#a85f2c'/><path d='M-16-6H14M-16 4H14' stroke='#d59662' stroke-width='1.800' stroke-linecap='round'/></g>",
            ["tereyagi"] = "<path d='M-20 4L-8-13H20L14 6V15H-20Z' fill='#e9b93c'/><path d='M-20 4L-8-13H20L14 4Z' fill='#ffe48a'/><path d='M-9-6H8' stroke='#fff8d8' stroke-width='3' stroke-linecap='round'/>",
            ["sut"] = "<path d='M-13-10L-8-19H8L13-10V20Q13 23 10 23H-10Q-13 23-13 20Z' fill='#e4eef4'/><path d='M-13-10H13V20Q13 23 10 23H-10Q-13 23-13 20Z' fill='#fff'/><rect x='-8' y='-24' width='16' height='6' rx='2' fill='#2d7f93'/><path d='M-13 2C-6-3 4 7 13 1V13C4 18-5 9-13 14Z' fill='#7cc3d3'/>",
            ["yogurt"] = "<path d='M-20-8H20L15 18Q14 22 10 22H-10Q-14 22-15 18Z' fill='#2d7f93'/><path d='M-16 8H16L14 16H-14Z' fill='#7cc3d3'/><ellipse cy='-8' rx='21' ry='8' fill='#dfe9ee'/><ellipse cy='-8.500' rx='17.500' ry='6' fill='#fff'/><path d='M-8-9C-3-13 5-6 9-10' stroke='#d3e0e6' stroke-width='2.400' stroke-linecap='round' fill='none'/>",
            ["krema"] = Bottle("#fff6e0", "#d8a24a"),
            ["yag"] = Bottle("#d9b52a", "#4c6b2a"),
            ["sirke"] = Bottle("#a34a2b", "#5b2a18"),
            ["soya"] = Bottle("#3b1d14", "#c5281a"),
            ["salca"] = Jar("#c5281a", "#ffe9c9", "#e9b93c"),
            ["bal"] = Jar("#eda11d", "#fff3cf", "#8a4b1e"),
            ["un"] = "<path d='M-15-12C-20 0-20 14-15 21H15C20 14 20 0 15-12Z' fill='#e6d5b4'/><path d='M-17-17C-8-11 8-11 17-17L14-9C6-6-6-6-14-9Z' fill='#cdb78e'/><circle cy='6' r='8' fill='#fffaf0'/><path d='M0 12V1M0 5L-4 1M0 5L4 1M0 9L-4 5M0 9L4 5' stroke='#c98a35' stroke-width='1.800' stroke-linecap='round'/>",
            ["seker"] = "<g transform='translate(-7 5)scale(.62)'>" + Cube("#d5dde2", "#fff", "#eef3f6") + "</g><g transform='translate(9 6)scale(.62)'>" + Cube("#d5dde2", "#fff", "#eef3f6") + "</g><g transform='translate(1 -9)scale(.62)'>" + Cube("#d5dde2", "#fff", "#eef3f6") + "</g>",
            ["baharat"] = Pile("#b3431c", "#e2733c"),
            ["tuz"] = "<path d='M-12-6H12L15 19Q15 22 12 22H-12Q-15 22-15 19Z' fill='#dce7ec'/><path d='M-12-6C-12-20 12-20 12-6Z' fill='#7d8d96'/><path d='M-5-11H-4M0-13H1M5-11H6' stroke='#fff' stroke-width='2.600' stroke-linecap='round'/><path d='M-9 4L-8 15' stroke='#fff' stroke-width='3.400' stroke-linecap='round'/>",
            ["su"] = "<path d='M0-22C10-8 16 0 16 8C16 17 9 22 0 22S-16 17-16 8C-16 0-10-8 0-22Z' fill='#4ba7c4'/><path d='M-8 6C-8 12-5 15-1 16' stroke='#d5f0f8' stroke-width='3.600' stroke-linecap='round' fill='none'/>",
            ["cilek"] = "<path d='M-16-9C-8-16 8-16 16-9C19 4 8 20 0 22C-8 20-19 4-16-9Z' fill='#d8283a'/><path d='M-7-3H-6M6-3H7M0 3H1M-5 9H-4M5 9H6' stroke='#ffd27a' stroke-width='3' stroke-linecap='round'/><path d='M0-10L-12-16L-5-18L0-24L5-18L12-16Z' fill='#4c9a35'/>",
            ["genel"] = "<circle r='18' fill='#e9b93c'/><path d='M0 11V-9M0-1C-9-1-10-9-9-11C-2-11 0-6 0-1ZM0 5C8 5 10-2 9-5C2-5 0 0 0 5Z' stroke='#fff' stroke-width='2.400' fill='#fff' stroke-linejoin='round'/>"
        };

        private static readonly Dictionary<string, string> ByName = new()
        {
            ["Domates"] = "domates", ["Domates püresi"] = "domates", ["Cherry domates"] = "kiraz", ["Salatalık"] = "salatalik", ["Soğan"] = "sogan",
            ["Taze soğan"] = "tazesogan", ["Pırasa"] = "tazesogan", ["Sarımsak"] = "sarimsak", ["Patates"] = "patates", ["Tatlı patates"] = "patates",
            ["Havuç"] = "havuc", ["Balkabağı"] = "havuc", ["Biber"] = "biber", ["Dolmalık biber"] = "biber", ["Kapya biber"] = "kapya", ["Patlıcan"] = "patlican", ["Kabak"] = "kabak",
            ["Ispanak"] = "ispanak", ["Pazı"] = "ispanak", ["Semizotu"] = "maydanoz", ["Roka"] = "maydanoz", ["Asma yaprağı"] = "ispanak", ["Marul"] = "marul",
            ["Lahana"] = "marul", ["Maydanoz"] = "maydanoz", ["Taze nane"] = "ispanak", ["Dereotu"] = "dereotu", ["Brokoli"] = "brokoli", ["Karnabahar"] = "brokoli",
            ["Enginar"] = "enginar", ["Bezelye"] = "bezelye", ["Taze fasulye"] = "tazesogan", ["Mantar"] = "mantar", ["Mısır"] = "misir", ["Zeytin"] = "zeytin",
            ["Avokado"] = "avokado", ["Limon"] = "limon", ["Limon suyu"] = "limon", ["Portakal"] = "portakal", ["Portakal suyu"] = "portakal", ["Elma"] = "elma",
            ["Muz"] = "muz", ["Çilek"] = "cilek", ["Dana kıyma"] = "kiyma", ["Dana eti"] = "et", ["Kuzu eti"] = "et", ["Ciğer"] = "et", ["Pastırma"] = "sucuk",
            ["Tavuk göğsü"] = "tavuk", ["Hindi eti"] = "tavuk", ["Tavuk but"] = "but", ["Tavuk"] = "but", ["Sucuk"] = "sucuk", ["Sosis"] = "sucuk", ["Salam"] = "sucuk",
            ["Somon"] = "somon", ["Yumurta"] = "yumurta", ["Yumurta akı"] = "yumurta", ["Yumurta sarısı"] = "yumurta", ["Süt"] = "sut", ["Yoğurt"] = "yogurt",
            ["Ayran"] = "sut", ["Badem sütü"] = "sut", ["Soya sütü"] = "sut", ["Yulaf sütü"] = "sut", ["Beyaz peynir"] = "peynir", ["Lor peyniri"] = "peynir",
            ["Mozzarella"] = "peynir", ["Krem peynir"] = "peynir", ["Tulum peyniri"] = "peynir", ["Kaşar peyniri"] = "kasar", ["Parmesan"] = "kasar",
            ["Tereyağı"] = "tereyagi", ["Margarin"] = "tereyagi", ["Krema"] = "krema", ["Pirinç"] = "pirinc", ["Bulgur"] = "bulgur", ["İrmik"] = "bulgur",
            ["Kuskus"] = "bulgur", ["Kinoa"] = "bulgur", ["Mercimek"] = "mercimek", ["Nohut"] = "nohut", ["Haşlanmış nohut"] = "nohut", ["Kuru fasulye"] = "fasulye",
            ["Barbunya"] = "fasulye", ["Börülce"] = "fasulye", ["Makarna"] = "penne", ["Erişte"] = "penne", ["Şehriye"] = "penne", ["Yulaf"] = "yulaf", ["Ekmek"] = "ekmek",
            ["Zeytinyağı"] = "yag", ["Ayçiçek yağı"] = "yag", ["Soya sosu"] = "soya", ["Sirke"] = "sirke", ["Nar ekşisi"] = "sirke", ["Domates salçası"] = "salca",
            ["Biber salçası"] = "salca", ["Ketçap"] = "salca", ["Bal"] = "bal", ["Pekmez"] = "bal", ["Reçel"] = "bal", ["Tahin"] = "bal", ["Şeker"] = "seker",
            ["Tuz"] = "tuz", ["Su"] = "su", ["Tarçın"] = "tarcin", ["Ceviz"] = "ceviz", ["Fındık"] = "findik", ["Badem"] = "badem", ["Çam fıstığı"] = "camfistigi",
            ["Antep fıstığı"] = "bezelye", ["Yer fıstığı"] = "badem", ["Fıstık"] = "findik", ["Tofu"] = "tofu", ["Nane"] = "maydanoz", ["Kekik"] = "dereotu"
        };

        public static string Key(CatalogItem? item, string? aisle = null)
        {
            if (item != null && ByName.TryGetValue(item.Name, out var key)) return key;
            return (item?.Aisle ?? aisle) switch
            {
                "Sebze" => "maydanoz",
                "Meyve" => "elma",
                "Et" => "et",
                "Balık" => "somon",
                "Süt" => "peynir",
                "Bakliyat" => "bulgur",
                "Fırın" => "ekmek",
                "Kuruyemiş" => "findik",
                "Temel" => "un",
                "Baharat" => "baharat",
                _ => "genel"
            };
        }

        public static bool Exists(string key) => Svg.ContainsKey(key);
        public static IEnumerable<string> Keys => Svg.Keys;
        public static string Get(string key) => Svg.GetValueOrDefault(key) ?? Svg["genel"];
        public static string N(double v) => Math.Round(v, 1).ToString(System.Globalization.CultureInfo.InvariantCulture);

        public static string Icon(string key)
        {
            var box = key switch
            {
                "bezelye" or "misir" or "camfistigi" => 14,
                "nohut" or "fasulye" or "findik" or "kiraz" or "zeytin" => 17,
                "but" => 29,
                _ => 26
            };
            return $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='{-box} {-box} {2 * box} {2 * box}'>{Get(key)}</svg>";
        }
    }
}
