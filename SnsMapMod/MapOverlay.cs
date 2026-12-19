// SnsMapMod - carte en jeu pour Salt and Sacrifice
// Touche M : cache -> mini-carte (coin) -> carte complète -> cache.
// Appelé une fois par image depuis ProjectMage.director.GameDraw.DrawGame(),
// à l'intérieur du SpriteBatch du HUD (juste avant son End()).
using System;
using System.IO;
using Common;
using ProjectMage;
using ProjectMage.character;
using ProjectMage.gamestate;
using ProjectMage.player;
using SalmonMaps.map;
using XG = Microsoft.Xna.Framework.Graphics;
using XI = Microsoft.Xna.Framework.Input;
using XColor = Microsoft.Xna.Framework.Color;

namespace SnsMapMod
{
    public static class MapOverlay
    {
        const int MODE_OFF = 0, MODE_MINI = 1, MODE_FULL = 2;
        static int mode = MODE_OFF;
        static bool prevKey;
        static bool disabled;

        static object builtFor;          // the Map.col array the texture was made from
        static Common.Texture2D mapTex;
        static XG.Texture2D xnaTex;
        static int mapW, mapH;
        const int K_OBELISK = 0, K_BOSS = 1, K_NPC = 2, K_DOOR = 3, K_ZIP = 4, K_CHEST = 5, K_SACK = 6, K_CLUE = 7;
        class Marker { public float x, y; public int kind, segIdx; public string doneFlag, hideFlag, showFlag, zip; public bool done, hidden, canOpen, mimic; public int clueState; public string clueMission; }
        static Marker[] markers = new Marker[0];
        static Marker[] npcMarkers = new Marker[0]; // NPCs currently present, from the live characters
        static float[][] zipLines = new float[0][];
        static float stateTimer = 99f;
        static bool IsDoor(string t)
        {
            return t == "door" || t == "door_rnd" || t.StartsWith("magedoor") || t.StartsWith("mgdoor") || t == "treedoor"
                || t.StartsWith("tree_magedoor") || t == "firedoor" || t == "skydoor" || t == "switch" || t == "red_switch";
        }

        // visited cells (fog of war), per collision grid
        static bool[,] seen;
        static int[] lastCol;          // collision values the texture was drawn from
        static float colTimer;
        static XColor[] pixels;
        static bool texDirty;

        static float time;

        // ---- texts per game language (Game1.language: 0 en, 1 fr, 2 it, 3 de, 4 es, 5 pt-br,
        //      6 ja, 7 zh-hans, 8 ko, 9 ru, 10 pl, 11 zh-hant); CJK texts only use glyphs the game's fonts contain
        const int S_title = 0;
        const int S_keyM = 1;
        const int S_keyN = 2;
        const int S_fogAll = 3;
        const int S_fogExplored = 4;
        const int S_mages = 5;
        const int S_chests = 6;
        const int S_sacks = 7;
        const int S_doorClosed = 8;
        const int S_doorOpenable = 9;
        const int S_doorOpen = 10;
        const int S_grapple = 11;
        const int S_luna = 12;
        const int S_ether = 13;
        const int S_zip = 14;
        const int S_keysHint = 15;
        const int S_miniHint = 16;
        const int S_fObelisk = 17;
        const int S_fBoss = 18;
        const int S_fNpc = 19;
        const int S_fDoor = 20;
        const int S_fMage = 21;
        const int S_fHiddenMage = 22;
        const int S_fChest = 23;
        const int S_fSack = 24;
        const int S_fMageTracked = 25;
        const int S_fMageAll = 26;
        const int S_fClue = 27;
        const int S_clueAvail = 28;
        const int S_clueLater = 29;
        const int S_clueUsed = 30;
        const int S_salt = 31;
        const int S_saltElsewhere = 32;
        static readonly string[][] STR = {
            new[] { "Map", "M   minimap / map / hide", "N   fog: ", "show all", "explored areas", "Mages visible: ", "Chests left: ", "Sacks: ", "closed door", "can open now", "open", "grapple point", "Luna point", "ether vent", "zipline (2 linked anchors)", "Keys 1-8 work while the map is open", "M: full map", "Obelisks", "Bosses", "NPCs", "Doors and levers", "Mages", "Mages hidden by the hunt", "Unopened chests", "Untaken sacks and pouches", "Mages (tracked only)", "Mages (all)", "Mage clues", "clue available", "clue not available now", "clue already used", "your lost salt", "Your lost salt is in another zone" },
            new[] { "Carte", "M   mini-carte / carte / masquer", "N   brouillard : ", "tout afficher", "zones explorées", "Mages visibles : ", "Coffres restants : ", "Sacs : ", "porte fermée", "ouvrable maintenant", "ouverte", "point de grappin", "point Luna", "évent d'éther", "tyrolienne (2 ancrages reliés)", "Touches 1 à 8 actives quand la carte est ouverte", "M : carte complète", "Obélisques", "Boss", "PNJ", "Portes et leviers", "Mages", "Mages cachés par la mission", "Coffres pas encore ouverts", "Sacs et bourses pas encore pris", "Mages (traqué seulement)", "Mages (tous)", "Indices de mages", "indice disponible", "indice indisponible pour l'instant", "indice déjà utilisé", "ton sel perdu", "Ton sel perdu est dans une autre zone" },
            new[] { "Mappa", "M   minimappa / mappa / nascondi", "N   nebbia: ", "mostra tutto", "zone esplorate", "Maghi visibili: ", "Forzieri rimasti: ", "Sacchi: ", "porta chiusa", "apribile ora", "aperta", "punto di aggancio", "punto Luna", "sfiato d'etere", "teleferica (2 ancoraggi collegati)", "Tasti 1-8 attivi con la mappa aperta", "M: mappa completa", "Obelischi", "Boss", "PNG", "Porte e leve", "Maghi", "Maghi nascosti dalla caccia", "Forzieri non ancora aperti", "Sacchi e borse non ancora presi", "Maghi (solo quello braccato)", "Maghi (tutti)", "Indizi dei maghi", "indizio disponibile", "indizio non disponibile ora", "indizio già usato", "il tuo sale perduto", "Il tuo sale perduto è in un'altra zona" },
            new[] { "Karte", "M   Minikarte / Karte / ausblenden", "N   Nebel: ", "alles zeigen", "erkundete Bereiche", "Sichtbare Magier: ", "Truhen übrig: ", "Säcke: ", "Tür geschlossen", "jetzt zu öffnen", "offen", "Greifpunkt", "Luna-Punkt", "Ätherschlot", "Seilbahn (2 verbundene Anker)", "Tasten 1-8 aktiv, wenn die Karte offen ist", "M: ganze Karte", "Obelisken", "Bosse", "NPCs", "Türen und Hebel", "Magier", "Von der Jagd versteckte Magier", "Ungeöffnete Truhen", "Nicht genommene Säcke und Beutel", "Magier (nur verfolgter)", "Magier (alle)", "Magier-Hinweise", "Hinweis verfügbar", "Hinweis gerade nicht verfügbar", "Hinweis schon benutzt", "dein verlorenes Salz", "Dein verlorenes Salz ist in einem anderen Gebiet" },
            new[] { "Mapa", "M   minimapa / mapa / ocultar", "N   niebla: ", "mostrar todo", "zonas exploradas", "Magos visibles: ", "Cofres restantes: ", "Sacos: ", "puerta cerrada", "se puede abrir", "abierta", "punto de garfio", "punto Luna", "respiradero de éter", "tirolina (2 anclajes unidos)", "Teclas 1-8 activas con el mapa abierto", "M: mapa completo", "Obeliscos", "Jefes", "PNJ", "Puertas y palancas", "Magos", "Magos ocultos por la cacería", "Cofres sin abrir", "Sacos y bolsas sin recoger", "Magos (solo el rastreado)", "Magos (todos)", "Pistas de magos", "pista disponible", "pista no disponible ahora", "pista ya usada", "tu sal perdida", "Tu sal perdida está en otra zona" },
            new[] { "Mapa", "M   minimapa / mapa / ocultar", "N   névoa: ", "mostrar tudo", "áreas exploradas", "Magos visíveis: ", "Baús restantes: ", "Sacos: ", "porta fechada", "pode abrir agora", "aberta", "ponto de gancho", "ponto Luna", "respiro de éter", "tirolesa (2 âncoras ligadas)", "Teclas 1-8 ativas com o mapa aberto", "M: mapa completo", "Obeliscos", "Chefes", "NPCs", "Portas e alavancas", "Magos", "Magos ocultos pela caçada", "Baús não abertos", "Sacos e bolsas não pegos", "Magos (só o rastreado)", "Magos (todos)", "Pistas de magos", "pista disponível", "pista indisponível agora", "pista já usada", "seu sal perdido", "Seu sal perdido está em outra área" },
            new[] { "マップ", "M   ミニマップ / マップ / 非表示", "N   霧: ", "すべて表示", "探索済み", "見えるメイジ: ", "残りの宝箱: ", "袋: ", "閉じた扉", "今開けられる", "開いた", "グラップルポイント", "ルナポイント", "エーテルの噴出口", "ジップライン (2つのアンカー)", "マップ表示中は1-8キーが使える", "M: 全体マップ", "オベリスク", "ボス", "NPC", "扉とレバー", "メイジ", "狩りで隠れたメイジ", "未開封の宝箱", "未取得の袋", "メイジ (追跡中のみ)", "メイジ (すべて)", "メイジの手がかり", "手がかり あり", "手がかり 今は不可", "手がかり 使用済み", "失ったソルト", "失ったソルトは別のエリアにある" },
            new[] { "地图", "M   小地图 / 地图 / 隐藏", "N   迷雾: ", "全部显示", "已探索区域", "可见法师: ", "剩余宝箱: ", "袋子: ", "门已关闭", "现在可以打开", "已打开", "钩索点", "露娜点", "以太喷口", "滑索 (2个相连的锚点)", "打开地图时可用1-8键", "M: 完整地图", "方尖碑", "首领", "NPC", "门和拉杆", "法师", "被狩猎隐藏的法师", "未打开的宝箱", "未拿取的袋子", "法师 (仅追踪中)", "法师 (全部)", "法师线索", "线索可用", "线索暂不可用", "线索已使用", "丢失的盐", "丢失的盐在其他区域" },
            new[] { "지도", "M   작은 지도 / 지도 / 숨기기", "N   안개: ", "모두 표시", "탐험한 지역", "보이는 마법사: ", "남은 상자: ", "자루: ", "닫힌 문", "지금 열 수 있음", "열림", "갈고리 지점", "루나 지점", "에테르 분출구", "짚라인 (연결된 고정점 2개)", "지도가 열려 있을 때 1-8 키 사용", "M: 전체 지도", "오벨리스크", "보스", "NPC", "문과 레버", "마법사", "사냥에 숨겨진 마법사", "열지 않은 상자", "줍지 않은 자루", "마법사 (추적 중만)", "마법사 (전체)", "마법사 단서", "단서 사용 가능", "단서 지금 사용 불가", "단서 이미 사용함", "잃어버린 소금", "잃어버린 소금은 다른 지역에 있음" },
            new[] { "Карта", "M   мини-карта / карта / скрыть", "N   туман: ", "показать всё", "исследованные зоны", "Видимые маги: ", "Сундуков осталось: ", "Мешков: ", "дверь закрыта", "можно открыть", "открыта", "точка крюка", "точка Луны", "эфирная отдушина", "канатная дорога (2 связанных якоря)", "Клавиши 1-8 работают при открытой карте", "M: полная карта", "Обелиски", "Боссы", "NPC", "Двери и рычаги", "Маги", "Маги, скрытые охотой", "Неоткрытые сундуки", "Невзятые мешки и кошели", "Маги (только отслеживаемый)", "Маги (все)", "Улики магов", "улика доступна", "улика сейчас недоступна", "улика уже использована", "потерянная соль", "Потерянная соль в другой зоне" },
            new[] { "Mapa", "M   minimapa / mapa / ukryj", "N   mgła: ", "pokaż wszystko", "zbadane obszary", "Widoczni magowie: ", "Pozostałe skrzynie: ", "Worki: ", "drzwi zamknięte", "można otworzyć", "otwarte", "punkt haka", "punkt Luny", "otwór eteru", "tyrolka (2 połączone kotwice)", "Klawisze 1-8 działają przy otwartej mapie", "M: pełna mapa", "Obeliski", "Bossowie", "NPC", "Drzwi i dźwignie", "Magowie", "Magowie ukryci przez polowanie", "Nieotwarte skrzynie", "Niezabrane worki i sakiewki", "Magowie (tylko tropiony)", "Magowie (wszyscy)", "Wskazówki magów", "wskazówka dostępna", "wskazówka teraz niedostępna", "wskazówka już użyta", "utracona sól", "Utracona sól jest w innym obszarze" },
            new[] { "地圖", "M   小地圖 / 地圖 / 隱藏", "N   迷霧: ", "全部顯示", "已探索區域", "可見法師: ", "剩餘寶箱: ", "袋子: ", "門已關閉", "現在可以打開", "已打開", "鉤索點", "露娜點", "以太噴口", "滑索 (2個相連的錨點)", "打開地圖時可用1-8鍵", "M: 完整地圖", "方尖碑", "首領", "NPC", "門和拉桿", "法師", "被狩獵隱藏的法師", "未打開的寶箱", "未拿取的袋子", "法師 (僅追蹤中)", "法師 (全部)", "法師線索", "線索可用", "線索暫不可用", "線索已使用", "遺失的鹽", "遺失的鹽在其他區域" },
        };
        static string T(int key)
        {
            int lang = Game1.language;
            string[] row = lang >= 0 && lang < STR.Length ? STR[lang] : STR[0];
            return row[key];
        }

        // filters, toggled with 1..6 while the full map is open, remembered between sessions
        const int F_OBELISK = 0, F_BOSS = 1, F_NPC = 2, F_DOOR = 3, F_MAGE = 4, F_CHEST = 5, F_SACK = 6, F_CLUE = 7;
        // key 5 cycles: 0 = only the mage the game tracks (default), 1 = all mages, 2 = none
        static int mageMode = 0;
        static bool[] show = { true, true, true, true, true, true, false, true };
        static readonly int[] FILTER_NAMES = { S_fObelisk, S_fBoss, S_fNpc, S_fDoor, S_fMage, S_fChest, S_fSack, S_fClue };
        static readonly string[] FILTER_KEY_NAMES = { "1", "2", "3", "4", "5", "6", "7", "8" };
        static readonly XI.Keys[] FILTER_KEYS = { XI.Keys.D1, XI.Keys.D2, XI.Keys.D3, XI.Keys.D4, XI.Keys.D5, XI.Keys.D6, XI.Keys.D7, XI.Keys.D8 };
        static bool[] prevFilterKey = new bool[8];
        static bool settingsLoaded;

        // live mages, refreshed every frame
        struct MageDot { public float x, y; public bool hidden, tracked; public string name; }
        static MageDot[] mageDots = new MageDot[8];
        static int mageCount;

        // text is drawn by the game's own font after our sprite batch
        struct TextItem { public string s; public float x, y, size; public Color col; public int align; }
        static readonly System.Collections.Generic.List<TextItem> texts = new System.Collections.Generic.List<TextItem>();
        static void Text(string str, float x, float y, Color col, float size, int align)
        { texts.Add(new TextItem { s = str, x = x, y = y, col = col, size = size, align = align }); }
        static bool revealAll, prevKeyN;
        static string zoneKey;
        static bool seenDirty;
        static float saveTimer, uploadTimer;
        static bool justOpened = true;

        static string Dir()
        {
            string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SnsMapMod");
            Directory.CreateDirectory(d);
            return d;
        }

        static void Log(string msg)
        {
            try { File.AppendAllText(Path.Combine(Dir(), "SnsMapMod.log"), DateTime.Now + " " + msg + Environment.NewLine); } catch { }
        }

        public static void Draw()
        {
            if (disabled) return;
            try { DrawInner(); }
            catch (Exception e)
            {
                disabled = true;   // never crash the game: switch the mod off and log why
                Log(e.ToString());
            }
        }

        static void DrawInner()
        {
            time += 1f / 60f;
            Game1 game = Game1.Instance;
            if (game == null) return;

            // --- toggle with M (only when the game window has focus)
            bool key = game.IsActive && XI.Keyboard.GetState().IsKeyDown(XI.Keys.M);
            if (key && !prevKey) { mode = (mode + 1) % 3; justOpened = true; }
            prevKey = key;
            bool keyN = game.IsActive && XI.Keyboard.GetState().IsKeyDown(XI.Keys.N);
            if (keyN && !prevKeyN && mode != MODE_OFF) { revealAll = !revealAll; if (pixels != null) RecolorAll(); }
            prevKeyN = keyN;
            if (!settingsLoaded) LoadSettings();
            for (int i = 0; i < FILTER_KEYS.Length; i++)
            {
                bool k = game.IsActive && XI.Keyboard.GetState().IsKeyDown(FILTER_KEYS[i]);
                if (k && !prevFilterKey[i] && mode == MODE_FULL)
                {
                    if (i == F_MAGE) { mageMode = (mageMode + 1) % 3; show[F_MAGE] = mageMode != 2; }
                    else show[i] = !show[i];
                    SaveSettings();
                }
                prevFilterKey[i] = k;
            }

            GameSession session = GameSessionMgr.gameSession;
            if (session == null || session.mapMgr == null) return;
            Map map = session.mapMgr.map;
            if (map == null || map.col == null || map.xUnits <= 0 || map.yUnits <= 0) return;

            Player[] players = PlayerMgr.player;
            if (players == null || session.mainPlayerIdx < 0 || session.mainPlayerIdx >= players.Length) return;
            Player p = players[session.mainPlayerIdx];
            if (p == null || !p.active || p.charIdx < 0 || p.charIdx >= CharMgr.character.Length) return;
            Character c = CharMgr.character[p.charIdx];
            if (c == null) return;

            if (!ReferenceEquals(builtFor, map.col)) { SaveSeen(); Build(map, game.GraphicsDevice, session.mapMgr.path); }

            stateTimer += 1f / 60f;
            if (stateTimer > 0.5f) { stateTimer = 0; RefreshStates(p); }

            float px = c.loc.X / Map.H_CELL, py = c.loc.Y / Map.V_CELL;
            Reveal((int)px, (int)py);
            CollectMages(session);
            colTimer += 1f / 60f;
            if (colTimer > 0.25f) { colTimer = 0f; CheckColChanges(); }
            uploadTimer += 1f / 60f;
            if (texDirty && mode != MODE_OFF && (uploadTimer > 0.1f || justOpened)) { xnaTex.SetData(pixels); texDirty = false; uploadTimer = 0; }
            justOpened = false;
            saveTimer += 1f / 60f;
            if (saveTimer > 15f) { saveTimer = 0; SaveSeen(); }

            if (mode == MODE_OFF || GameState.hideHUD) return;
            texts.Clear();

            XG.Viewport vp = game.GraphicsDevice.Viewport;
            float ui = vp.Height / 1080f;
            SpriteBatch sb = SpriteTools.sprite;
            Common.Texture2D white = Game1.nullTex;

            // our own batch with point sampling so 1-cell walls stay sharp
            SpriteTools.End();
            sb.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, SamplerState.PointClamp,
                     DepthStencilState.None, null, null, null);

            const float CW = 4f, CH = 3f; // a cell is 64x48 in game: keep 4:3
            if (mode == MODE_FULL)
            {
                int panelW = (int)(560 * ui), margin = (int)(24 * ui);
                int areaX = panelW + margin * 2, areaW = vp.Width - areaX - margin;
                float s = Math.Min(areaW / (mapW * CW), vp.Height * 0.92f / (mapH * CH));
                int w = (int)(mapW * CW * s), h = (int)(mapH * CH * s);
                int x0 = areaX + (areaW - w) / 2, y0 = (vp.Height - h) / 2;
                sb.Draw(white, new Rectangle(0, 0, vp.Width, vp.Height), new Color(0, 0, 0, 175));
                sb.Draw(mapTex, new Rectangle(x0, y0, w, h), Color.White);
                float sx = w / (float)mapW, sy = h / (float)mapH;
                DrawMarkers(sb, white, x0, y0, sx, sy, 0, 0, mapW, mapH, ui);
                DrawMages(sb, white, x0, y0, sx, sy, 0, 0, mapW, mapH, ui, null);
                DrawSalt(sb, white, x0, y0, sx, sy, 0, 0, mapW, mapH, ui, null);
                DrawPlayer(sb, white, x0 + px * sx, y0 + py * sy, ui);
                DrawLegend(sb, white, margin, margin, panelW, ui);
            }
            else
            {
                // corner minimap: a window of cells around the player
                int vw = 64, vh = 48;
                int sx0 = (int)px - vw / 2, sy0 = (int)py - vh / 2;
                int boxW = (int)(380 * ui), boxH = (int)(boxW * (vh * CH) / (vw * CW));
                int bx = vp.Width - boxW - (int)(30 * ui), by = (int)(30 * ui);
                sb.Draw(white, new Rectangle(bx - 3, by - 3, boxW + 6, boxH + 6), new Color(210, 200, 180, 200));
                sb.Draw(white, new Rectangle(bx, by, boxW, boxH), new Color(10, 10, 14, 215));
                // clip source window to the map, and the destination with it
                int cx0 = Math.Max(0, sx0), cy0 = Math.Max(0, sy0);
                int cx1 = Math.Min(mapW, sx0 + vw), cy1 = Math.Min(mapH, sy0 + vh);
                float sx = boxW / (float)vw, sy = boxH / (float)vh;
                if (cx1 > cx0 && cy1 > cy0)
                {
                    var dst = new Rectangle(bx + (int)((cx0 - sx0) * sx), by + (int)((cy0 - sy0) * sy),
                                            (int)((cx1 - cx0) * sx), (int)((cy1 - cy0) * sy));
                    sb.Draw(mapTex, dst, new Rectangle(cx0, cy0, cx1 - cx0, cy1 - cy0), Color.White);
                }
                DrawMarkers(sb, white, bx - sx0 * sx, by - sy0 * sy, sx, sy, sx0, sy0, sx0 + vw, sy0 + vh, ui);
                DrawMages(sb, white, bx - sx0 * sx, by - sy0 * sy, sx, sy, sx0, sy0, sx0 + vw, sy0 + vh, ui,
                          new Rectangle(bx, by, boxW, boxH));
                DrawSalt(sb, white, bx - sx0 * sx, by - sy0 * sy, sx, sy, sx0, sy0, sx0 + vw, sy0 + vh, ui,
                         new Rectangle(bx, by, boxW, boxH));
                DrawPlayer(sb, white, bx + (px - sx0) * sx, by + (py - sy0) * sy, ui);
                Text(T(S_miniHint), bx + boxW, by + boxH + 8 * ui, new Color(230, 222, 205, 220), 0.6f * ui, 2);
            }

            sb.End();
            SpriteTools.BeginAlpha(); // give the HUD its batch back; the game ends it itself
            foreach (TextItem t in texts)
                // the game's font draws from the baseline (glyph cell origin at 48 of 64, half scale): move to top-aligned
                Menumancer.hud.Text.DrawText(new System.Text.StringBuilder(t.s), new Vector2(t.x, t.y + 24f * t.size), t.col, t.size, t.align);
            texts.Clear();
        }

        static void CollectMages(GameSession session)
        {
            mageCount = 0;
            var mm = session.mageMgr;
            if (mm == null || mm.mage == null) return;
            Character[] chars = CharMgr.character;
            foreach (var mg in mm.mage)
            {
                if (mg == null || !mg.exists || mg.charIdx < 0 || mg.charIdx >= chars.Length) continue;
                Character ch = chars[mg.charIdx];
                if (ch == null || !ch.exists || mageCount >= mageDots.Length) continue;
                mageDots[mageCount++] = new MageDot { x = ch.loc.X / Map.H_CELL, y = ch.loc.Y / Map.V_CELL, hidden = mg.missionInvisible, tracked = IsTracked(session, mg), name = MageName(ch) };
            }
        }

        // the creature's own title in the game language (the game's fonts contain these words), else its internal name
        static string MageName(Character ch)
        {
            try
            {
                var defs = Bestiary.monsters.MonsterCatalog.monsterDef;
                if (ch.monsterIdx < 0 || ch.monsterIdx >= defs.Count) return null;
                var d = defs[ch.monsterIdx];
                int lang = Game1.language;
                if (d.title != null)
                {
                    if (lang >= 0 && lang < d.title.Length && !string.IsNullOrEmpty(d.title[lang])) return d.title[lang];
                    if (d.title.Length > 0 && !string.IsNullOrEmpty(d.title[0])) return d.title[0];
                }
                return d.name;
            }
            catch { return null; }
        }

        // every mage present is shown, including those a clue-started hunt marks as hidden
        static bool MageVisible(MageDot m) { return mageMode == 1 || (mageMode == 0 && m.tracked); }

        // exactly the game's hunt smoke rule (MageParticles.UpdateHintEffects):
        //  - never an optional mage, and only with enough Hazeburnt tracking charge
        //  - a mage hidden by the mission (hunt extras, roaming mages) only while the Bowl of Fleeting Knowledge
        //    effect is on, or once it is past half its hunt and no other present mage is further along
        static bool IsTracked(GameSession session, ProjectMage.gamestate.mage.Mage mg)
        {
            try
            {
                if (mg.optional) return false;
                var h = session.hazeburntMgr;
                if (h != null && h.hazeCharge < h.chargeToTrack) return false;
                if (!mg.missionInvisible) return true;
                if (session.roamingMageHintFrame > 0f) return true;
                if (session.switchMissionParentIdx > -1) return false;
                if (mg.cycle < mg.totalCycles / 2) return false;
                Character[] chars = CharMgr.character;
                foreach (var o in session.mageMgr.mage)
                {
                    if (o == null || o == mg || o.charIdx < 0 || o.charIdx >= chars.Length) continue;
                    Character oc = chars[o.charIdx];
                    if (oc != null && oc.mageIdx > -1 && oc.exists && o.cycle > mg.cycle) return false;
                }
                return true;
            }
            catch { return false; }
        }

        static readonly Color MAGE_COL = new Color(185, 95, 255, 255);
        static readonly Color ZIP_COL = new Color(225, 140, 80, 255);
        static readonly Color[] CLUE_COLS = { new Color(150, 255, 140, 255), new Color(160, 160, 170, 255), new Color(95, 90, 100, 255) };
        static readonly Color CHEST_COL = new Color(200, 140, 75, 255);
        static readonly Color SACK_COL = new Color(205, 190, 150, 255);

        static void DrawMages(SpriteBatch sb, Common.Texture2D white, float ox, float oy, float sx, float sy,
                              float minX, float minY, float maxX, float maxY, float ui, Rectangle? box)
        {
            float pulse = 0.5f + 0.5f * (float)Math.Sin(time * 4);
            int b = (int)(13 * ui);
            for (int i = 0; i < mageCount; i++)
            {
                MageDot m = mageDots[i];
                if (!MageVisible(m)) continue;
                float x = ox + m.x * sx, y = oy + m.y * sy;
                bool inside = m.x >= minX && m.x < maxX && m.y >= minY && m.y < maxY;
                if (inside)
                {
                    int halo = (int)(b * (2.4f + pulse));
                    Diamond(sb, white, (int)x, (int)y, halo, new Color(185, 95, 255, (int)(70 + 60 * pulse)));
                    Diamond(sb, white, (int)x, (int)y, b + 3, new Color(15, 8, 20, 255));
                    Diamond(sb, white, (int)x, (int)y, b, MAGE_COL);
                    Diamond(sb, white, (int)x, (int)y, Math.Max(2, b / 3), new Color(255, 240, 255, 255));
                    if (m.name != null)
                    {
                        float ts = box.HasValue ? 0.5f * ui : 0.62f * ui;
                        if (box.HasValue) // minimap: centred above the marker
                            Text(m.name, x, y - b - 26 * ts, new Color(225, 190, 255, 255), ts, 1);
                        else              // full map: to the right of the marker
                            Text(m.name, x + b + 10 * ui, y - 15 * ts, new Color(225, 190, 255, 255), ts, 0);
                    }
                }
                else if (box.HasValue)
                {
                    // arrow on the minimap edge, pointing at the mage
                    Rectangle r = box.Value;
                    float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f;
                    float dx = x - cx, dy = y - cy;
                    float len = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (len < 1) continue;
                    dx /= len; dy /= len;
                    float inset = 14 * ui;
                    float tx = Math.Abs(dx) > 1e-4f ? (r.Width / 2f - inset) / Math.Abs(dx) : float.MaxValue;
                    float ty = Math.Abs(dy) > 1e-4f ? (r.Height / 2f - inset) / Math.Abs(dy) : float.MaxValue;
                    float t = Math.Min(tx, ty);
                    float ax = cx + dx * t, ay = cy + dy * t;
                    float ang = (float)Math.Atan2(dy, dx);
                    float al = 22 * ui, aw = 6 * ui;
                    var dark = new Color(15, 8, 20, 255);
                    // shaft (dark outline then colour), then the head as a diamond at the tip
                    sb.Draw(white, new Vector2(ax - dx * al, ay - dy * al), null, dark, ang, new Vector2(0f, 0.5f), new Vector2(al + 2, aw + 3), SpriteEffects.None, 0f);
                    sb.Draw(white, new Vector2(ax - dx * al, ay - dy * al), null, MAGE_COL, ang, new Vector2(0f, 0.5f), new Vector2(al, aw), SpriteEffects.None, 0f);
                    Diamond(sb, white, (int)ax, (int)ay, (int)(15 * ui), dark);
                    Diamond(sb, white, (int)ax, (int)ay, (int)(12 * ui), MAGE_COL);
                    if (m.name != null)
                    {
                        // name inside the frame, next to the arrow, on the side facing the centre
                        float ts = 0.45f * ui;
                        float lx = ax - dx * (al + 6 * ui), ly = ay - dy * (al + 6 * ui) - 12 * ts;
                        int align = dx > 0.3f ? 2 : dx < -0.3f ? 0 : 1;
                        Text(m.name, lx, ly, new Color(225, 190, 255, 255), ts, align);
                    }
                }
            }
        }

        static readonly Color SALT_COL = new Color(255, 245, 215, 255);

        // where the salt you lost on death lies (the game keeps it in PlayerStats.droppedXP*)
        // 1 = in this zone, 0 = none, -1 = in another zone
        static int SaltState(out float x, out float y, out long amount)
        {
            x = y = 0; amount = 0;
            try
            {
                Player p = PlayerMgr.player[GameSessionMgr.gameSession.mainPlayerIdx];
                var st = p.stats;
                if (st == null || st.droppedXPArea < 0 || st.droppedXP <= 0) return 0;
                amount = st.droppedXP;
                if (st.droppedXPArea != GameSessionMgr.gameSession.currentArea) return -1;
                x = st.droppedXPVec.X / Map.H_CELL; y = st.droppedXPVec.Y / Map.V_CELL;
                return 1;
            }
            catch { return 0; }
        }

        static void DrawSalt(SpriteBatch sb, Common.Texture2D white, float ox, float oy, float sx, float sy,
                             float minX, float minY, float maxX, float maxY, float ui, Rectangle? box)
        {
            float mx, my; long amount;
            int st = SaltState(out mx, out my, out amount);
            if (st == 0) return;
            var dark = new Color(20, 14, 6, 255);
            if (st < 0)
            {
                if (!box.HasValue) return; // full map: said in the legend
                Rectangle bx = box.Value;
                Text(T(S_saltElsewhere), bx.X + bx.Width, bx.Y + bx.Height + 34 * ui, SALT_COL, 0.55f * ui, 2);
                return;
            }
            float pulse = 0.5f + 0.5f * (float)Math.Sin(time * 5);
            float x = ox + mx * sx, y = oy + my * sy;
            int b = (int)(12 * ui);
            string label = amount.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(",", " ");
            bool inside = mx >= minX && mx < maxX && my >= minY && my < maxY;
            if (inside)
            {
                int halo = (int)(b * (2.6f + pulse));
                Diamond(sb, white, (int)x, (int)y, halo, new Color(255, 225, 140, (int)(60 + 70 * pulse)));
                Diamond(sb, white, (int)x, (int)y, b + 3, dark);
                Diamond(sb, white, (int)x, (int)y, b, SALT_COL);
                Diamond(sb, white, (int)x, (int)y, Math.Max(2, b / 3), new Color(255, 190, 60, 255));
                float ts = box.HasValue ? 0.5f * ui : 0.62f * ui;
                if (box.HasValue) Text(label, x, y - b - 26 * ts, SALT_COL, ts, 1);
                else Text(T(S_salt) + "  " + label, x + b + 10 * ui, y - 15 * ts, SALT_COL, ts, 0);
            }
            else if (box.HasValue)
            {
                // arrow on the minimap edge, pointing at the salt
                Rectangle r = box.Value;
                float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f;
                float dx = x - cx, dy = y - cy, len = (float)Math.Sqrt(dx * dx + dy * dy);
                if (len < 1) return;
                dx /= len; dy /= len;
                float inset = 14 * ui;
                float tx = Math.Abs(dx) > 1e-4f ? (r.Width / 2f - inset) / Math.Abs(dx) : float.MaxValue;
                float ty = Math.Abs(dy) > 1e-4f ? (r.Height / 2f - inset) / Math.Abs(dy) : float.MaxValue;
                float t = Math.Min(tx, ty);
                float ax = cx + dx * t, ay = cy + dy * t, ang = (float)Math.Atan2(dy, dx);
                float al = 22 * ui, aw = 6 * ui;
                sb.Draw(white, new Vector2(ax - dx * al, ay - dy * al), null, dark, ang, new Vector2(0f, 0.5f), new Vector2(al + 2, aw + 3), SpriteEffects.None, 0f);
                sb.Draw(white, new Vector2(ax - dx * al, ay - dy * al), null, SALT_COL, ang, new Vector2(0f, 0.5f), new Vector2(al, aw), SpriteEffects.None, 0f);
                Diamond(sb, white, (int)ax, (int)ay, (int)(15 * ui), dark);
                Diamond(sb, white, (int)ax, (int)ay, (int)(12 * ui), SALT_COL);
                float ts = 0.45f * ui;
                int align = dx > 0.3f ? 2 : dx < -0.3f ? 0 : 1;
                Text(label, ax - dx * (al + 6 * ui), ay - dy * (al + 6 * ui) - 12 * ts, SALT_COL, ts, align);
            }
        }

        static void DrawLegend(SpriteBatch sb, Common.Texture2D white, int x, int y, int w, float ui)
        {
            float line = 38 * ui, ts = 0.72f * ui;
            var ink = new Color(235, 228, 212, 255);
            var dim = new Color(150, 145, 135, 200);
            int rows = 4 + FILTER_NAMES.Length + 13;
            int h = (int)(rows * line + 30 * ui);
            sb.Draw(white, new Rectangle(x - 2, y - 2, w + 4, h + 4), new Color(210, 200, 180, 160));
            sb.Draw(white, new Rectangle(x, y, w, h), new Color(12, 12, 16, 235));
            float tx = x + 22 * ui, cy = y + 16 * ui;

            Text(T(S_title), tx, cy, ink, 0.95f * ui, 0); cy += line * 1.3f;
            Text(T(S_keyM), tx, cy, ink, ts, 0); cy += line;
            Text(T(S_keyN) + (revealAll ? T(S_fogAll) : T(S_fogExplored)), tx, cy, ink, ts, 0); cy += line * 1.4f;

            Color[] sw = { new Color(235, 185, 70, 255), new Color(235, 50, 40, 255), new Color(90, 215, 235, 255),
                           new Color(245, 165, 40, 255), MAGE_COL, CHEST_COL, SACK_COL, CLUE_COLS[0] };
            for (int i = 0; i < FILTER_NAMES.Length; i++)
            {
                int bxx = (int)(tx + 30 * ui), byy = (int)(cy + 6 * ui), bs = (int)(18 * ui);
                sb.Draw(white, new Rectangle(bxx - 2, byy - 2, bs + 4, bs + 4), show[i] ? sw[i] : dim);
                sb.Draw(white, new Rectangle(bxx, byy, bs, bs), show[i] ? sw[i] : new Color(12, 12, 16, 255));
                Text(FILTER_KEY_NAMES[i], tx, cy, ink, ts, 0);
                int label = i == F_MAGE ? (mageMode == 0 ? S_fMageTracked : mageMode == 1 ? S_fMageAll : S_fMage) : FILTER_NAMES[i];
                Text(T(label), tx + 64 * ui, cy, show[i] ? ink : dim, ts, 0);
                cy += line;
            }
            int present = 0;
            for (int i = 0; i < mageCount; i++) if (MageVisible(mageDots[i])) present++;
            int chests = 0, sacks = 0;
            foreach (Marker m in markers) { if (m.hidden) continue; if (m.kind == K_CHEST) chests++; else if (m.kind == K_SACK) sacks++; }
            Text(T(S_mages) + present + "   " + T(S_chests) + chests + "   " + T(S_sacks) + sacks, tx, cy + 4 * ui, dim, 0.58f * ui, 0); cy += line * 1.4f;

            // door colours
            Color[] dc = { new Color(230, 55, 45, 255), new Color(245, 165, 40, 255), new Color(70, 215, 95, 255) };
            string[] dn = { T(S_doorClosed), T(S_doorOpenable), T(S_doorOpen) };
            for (int i = 0; i < 3; i++)
            {
                int bxx = (int)(tx + 4 * ui), byy = (int)(cy + 2 * ui);
                sb.Draw(white, new Rectangle(bxx, byy, (int)(10 * ui), (int)(26 * ui)), dc[i]);
                Text(dn[i], tx + 34 * ui, cy, ink, ts, 0);
                cy += line;
            }
            cy += line * 0.4f;
            Color[] tc = { new Color(110, 215, 130, 255), new Color(250, 235, 150, 255), new Color(95, 225, 225, 255), ZIP_COL };
            string[] tn = { T(S_grapple), T(S_luna), T(S_ether), T(S_zip) };
            for (int i = 0; i < 4; i++)
            {
                int bs = (int)(14 * ui);
                sb.Draw(white, new Rectangle((int)(tx + 2 * ui), (int)(cy + 8 * ui), bs, bs), tc[i]);
                Text(tn[i], tx + 34 * ui, cy, ink, ts, 0);
                cy += line;
            }
            string[] cn = { T(S_clueAvail), T(S_clueLater), T(S_clueUsed) };
            for (int i = 0; i < 3; i++)
            {
                int bs = (int)(14 * ui);
                sb.Draw(white, new Rectangle((int)(tx + 2 * ui), (int)(cy + 8 * ui), bs, bs), CLUE_COLS[i]);
                Text(cn[i], tx + 34 * ui, cy, ink, ts, 0);
                cy += line;
            }
            {
                float smx, smy; long samt;
                int sst = SaltState(out smx, out smy, out samt);
                Diamond(sb, white, (int)(tx + 9 * ui), (int)(cy + 15 * ui), (int)(15 * ui), SALT_COL);
                string sl = sst < 0 ? T(S_saltElsewhere) : T(S_salt);
                if (sst != 0) sl += "  (" + samt.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(",", " ") + ")";
                Text(sl, tx + 34 * ui, cy, sst != 0 ? SALT_COL : ink, ts, 0);
                cy += line;
            }
            Text(T(S_keysHint), tx, cy + 6 * ui, dim, 0.58f * ui, 0);
        }

        static string SettingsFile() { return Path.Combine(Dir(), "filters_v3.txt"); }

        static void LoadSettings()
        {
            settingsLoaded = true;
            try
            {
                if (!File.Exists(SettingsFile())) return;
                string v = File.ReadAllText(SettingsFile()).Trim();
                for (int i = 0; i < show.Length && i < v.Length; i++) show[i] = v[i] == '1';
                if (v.Length > show.Length && v[show.Length] >= '0' && v[show.Length] <= '2') mageMode = v[show.Length] - '0';
                show[F_MAGE] = mageMode != 2;
            }
            catch (Exception e) { Log("settings: " + e.Message); }
        }

        static void SaveSettings()
        {
            try
            {
                var b = new System.Text.StringBuilder();
                foreach (bool v in show) b.Append(v ? '1' : '0');
                b.Append((char)('0' + mageMode));
                File.WriteAllText(SettingsFile(), b.ToString());
            }
            catch (Exception e) { Log("settings: " + e.Message); }
        }

        static void DrawPlayer(SpriteBatch sb, Common.Texture2D white, float x, float y, float ui)
        {
            float pulse = 0.6f + 0.4f * (float)Math.Sin(time * 6);
            int r = Math.Max(4, (int)(9 * ui));
            int halo = (int)(r * (2.2f + pulse));
            sb.Draw(white, new Rectangle((int)x - halo / 2, (int)y - halo / 2, halo, halo), new Color(255, 70, 50, (int)(90 * pulse)));
            sb.Draw(white, new Rectangle((int)x - r / 2 - 2, (int)y - r / 2 - 2, r + 4, r + 4), new Color(20, 10, 10, 255));
            sb.Draw(white, new Rectangle((int)x - r / 2, (int)y - r / 2, r, r), new Color(255, 80, 60, 255));
        }

        static void DrawMarkers(SpriteBatch sb, Common.Texture2D white, float ox, float oy, float sx, float sy,
                                float minX, float minY, float maxX, float maxY, float ui)
        {
            int r = Math.Max(4, (int)(8 * ui));
            var dark = new Color(15, 12, 10, 255);
            foreach (float[] z in zipLines)
                {
                    // keep only the part of the rope inside the view (the minimap frame)
                    if (!Revealed(z[0], z[1]) || !Revealed(z[2], z[3])) continue; // both anchors explored
                    float ax = z[0], ay = z[1], bx = z[2], by = z[3];
                    if (!ClipSegment(ref ax, ref ay, ref bx, ref by, minX, minY, maxX, maxY)) continue;
                    float x1 = ox + ax * sx, y1 = oy + ay * sy, x2 = ox + bx * sx, y2 = oy + by * sy;
                    float dx = x2 - x1, dy = y2 - y1, len = (float)Math.Sqrt(dx * dx + dy * dy);
                    float ang = (float)Math.Atan2(dy, dx);
                    float th = Math.Max(2f, 3f * ui);
                    sb.Draw(white, new Vector2(x1, y1), null, new Color(15, 10, 5, 200), ang, new Vector2(0f, 0.5f), new Vector2(len, th + 2), SpriteEffects.None, 0f);
                    sb.Draw(white, new Vector2(x1, y1), null, ZIP_COL, ang, new Vector2(0f, 0.5f), new Vector2(len, th), SpriteEffects.None, 0f);
                }
            // draw order: sacks, ziplines, chests, doors, NPCs, obelisks, bosses on top
            int[] order = { K_SACK, K_ZIP, K_CHEST, K_DOOR, K_CLUE, K_NPC, K_OBELISK, K_BOSS };
            for (int pass = 0; pass < order.Length; pass++)
            {
                int kind = order[pass];
                foreach (Marker m in (kind == K_NPC ? npcMarkers : markers))
                {
                    if (m.kind != kind || m.hidden) continue;
                    int fi = kind == K_OBELISK ? F_OBELISK : kind == K_BOSS ? F_BOSS : kind == K_NPC ? F_NPC : kind == K_ZIP ? -1
                              : kind == K_CHEST ? F_CHEST : kind == K_SACK ? F_SACK : kind == K_CLUE ? F_CLUE : F_DOOR;
                    if (fi >= 0 && !show[fi]) continue;
                    if (!Revealed(m.x, m.y)) continue; // only where the map has been explored (N shows all)
                    if (m.x < minX || m.x >= maxX || m.y < minY || m.y >= maxY) continue;
                    int x = (int)(ox + m.x * sx), y = (int)(oy + m.y * sy);
                    if (kind == K_OBELISK)
                    {
                        Box(sb, white, x, y, r, r * 2, dark, new Color(235, 185, 70, 255));
                    }
                    else if (kind == K_DOOR)
                    {
                        Color col = m.done ? new Color(70, 215, 95, 255)        // opened
                                  : m.canOpen ? new Color(245, 165, 40, 255)  // can be opened now
                                  : new Color(230, 55, 45, 255);              // locked
                        Box(sb, white, x, y, Math.Max(3, r * 2 / 3), r * 2, dark, col);
                    }
                    else if (kind == K_CHEST)
                    {
                        // a small chest: wide box, lid line, latch (mimics look the same, as in the game)
                        int cw = (int)(r * 1.6f), ch = Math.Max(4, (int)(r * 1.1f));
                        Box(sb, white, x, y, cw, ch, dark, CHEST_COL);
                        sb.Draw(white, new Rectangle(x - cw / 2, y - ch / 2 + ch / 3, cw, Math.Max(1, ch / 6)), new Color(90, 55, 25, 255));
                        sb.Draw(white, new Rectangle(x - 1, y - 1, Math.Max(2, r / 4), Math.Max(2, r / 4)), new Color(255, 230, 120, 255));
                    }
                    else if (kind == K_CLUE)
                    {
                        // a framed "?" in the clue's state colour
                        Color col = CLUE_COLS[Math.Max(0, Math.Min(2, m.clueState))];
                        int cs = (int)(r * 1.5f);
                        Box(sb, white, x, y, cs, cs, dark, col);
                        sb.Draw(white, new Rectangle(x - cs / 2 + 2, y - cs / 2 + 2, cs - 4, cs - 4), new Color(20, 16, 24, 255));
                        Text("?", x, y - cs * 0.55f, col, Math.Max(0.35f, cs / 30f), 1);
                    }
                    else if (kind == K_SACK)
                    {
                        int ss = Math.Max(3, (int)(r * 0.7f));
                        Box(sb, white, x, y, ss, ss, dark, SACK_COL);
                    }
                    else if (kind == K_ZIP)
                    {
                        Box(sb, white, x, y, r, r, dark, ZIP_COL);
                    }
                    else if (kind == K_NPC)
                    {
                        Box(sb, white, x, y, r, r, dark, new Color(90, 215, 235, 255));
                    }
                    else // boss: diamond, red while alive, grey once beaten
                    {
                        int b = (int)(r * 1.5f);
                        Color col = m.done ? new Color(120, 120, 120, 230) : new Color(235, 50, 40, 255);
                        Diamond(sb, white, x, y, b + 3, dark);
                        Diamond(sb, white, x, y, b, col);
                        if (!m.done) Diamond(sb, white, x, y, Math.Max(2, b / 3), new Color(255, 220, 200, 255));
                    }
                }
            }
        }

        // Liang-Barsky: clip the segment (x0,y0)-(x1,y1) to the box; false when nothing is left
        static bool ClipSegment(ref float x0, ref float y0, ref float x1, ref float y1,
                                float minX, float minY, float maxX, float maxY)
        {
            float t0 = 0f, t1 = 1f, dx = x1 - x0, dy = y1 - y0;
            float[] p = { -dx, dx, -dy, dy };
            float[] q = { x0 - minX, maxX - x0, y0 - minY, maxY - y0 };
            for (int i = 0; i < 4; i++)
            {
                if (p[i] == 0f) { if (q[i] < 0f) return false; continue; }
                float t = q[i] / p[i];
                if (p[i] < 0f) { if (t > t1) return false; if (t > t0) t0 = t; }
                else { if (t < t0) return false; if (t < t1) t1 = t; }
            }
            float nx0 = x0 + t0 * dx, ny0 = y0 + t0 * dy, nx1 = x0 + t1 * dx, ny1 = y0 + t1 * dy;
            x0 = nx0; y0 = ny0; x1 = nx1; y1 = ny1;
            return true;
        }

        static void Box(SpriteBatch sb, Common.Texture2D white, int x, int y, int w, int h, Color edge, Color fill)
        {
            sb.Draw(white, new Rectangle(x - w / 2 - 1, y - h / 2 - 1, w + 2, h + 2), edge);
            sb.Draw(white, new Rectangle(x - w / 2, y - h / 2, w, h), fill);
        }

        static void Diamond(SpriteBatch sb, Common.Texture2D white, int x, int y, int size, Color col)
        {
            // a square of side 'size' turned 45 degrees around its centre
            sb.Draw(white, new Vector2(x, y), null, col, (float)(Math.PI / 4), new Vector2(0.5f, 0.5f),
                    new Vector2(size * 0.75f, size * 0.75f), SpriteEffects.None, 0f);
        }

        static void SnapshotCols()
        {
            lastCol = new int[mapW * mapH];
            var grid = (Map.Col[,])builtFor;
            for (int y = 0; y < mapH; y++)
                for (int x = 0; x < mapW; x++)
                    lastCol[y * mapW + x] = grid[x, y].col;
        }

        // ladders that deploy and wooden/stone doors that open are "sequences": the game rewrites
        // collision cells while you play, so redraw the cells that changed since the last look
        static void CheckColChanges()
        {
            if (lastCol == null) return;
            var grid = (Map.Col[,])builtFor;
            for (int y = 0; y < mapH; y++)
                for (int x = 0; x < mapW; x++)
                {
                    int i = y * mapW + x, v = grid[x, y].col;
                    if (v == lastCol[i]) continue;
                    lastCol[i] = v;
                    if (revealAll || seen[x, y]) { pixels[i] = CellColor(v); texDirty = true; }
                }
        }

        static void SaveSeen()
        {
            if (!seenDirty || seen == null || zoneKey == null) return;
            seenDirty = false;
            try
            {
                var b = new byte[8 + (mapW * mapH + 7) / 8];
                BitConverter.GetBytes(mapW).CopyTo(b, 0);
                BitConverter.GetBytes(mapH).CopyTo(b, 4);
                for (int y = 0; y < mapH; y++)
                    for (int x = 0; x < mapW; x++)
                        if (seen[x, y]) { int i = y * mapW + x; b[8 + i / 8] |= (byte)(1 << (i % 8)); }
                File.WriteAllBytes(Path.Combine(Dir(), zoneKey + ".fog"), b);
            }
            catch (Exception e) { Log("save: " + e.Message); }
        }

        static void LoadSeen()
        {
            try
            {
                string f = Path.Combine(Dir(), zoneKey + ".fog");
                if (!File.Exists(f)) return;
                byte[] b = File.ReadAllBytes(f);
                if (b.Length < 8 || BitConverter.ToInt32(b, 0) != mapW || BitConverter.ToInt32(b, 4) != mapH) return;
                for (int y = 0; y < mapH; y++)
                    for (int x = 0; x < mapW; x++)
                    { int i = y * mapW + x; if (8 + i / 8 < b.Length && (b[8 + i / 8] & (1 << (i % 8))) != 0) seen[x, y] = true; }
            }
            catch (Exception e) { Log("load: " + e.Message); }
        }

        static void RecolorAll()
        {
            for (int y = 0; y < mapH; y++)
                for (int x = 0; x < mapW; x++)
                    pixels[y * mapW + x] = (revealAll || seen[x, y]) ? CellColor(builtCol(x, y)) : new XColor(0, 0, 0, 0);
            texDirty = true;
        }

        // true when the cell under (x, y) has been explored, or when the whole area is shown with N
        static bool Revealed(float x, float y)
        {
            if (revealAll) return true;
            int cx = (int)x, cy = (int)y;
            // also look at the neighbours: markers often sit right on a wall or just above the floor
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    int px = cx + dx, py = cy + dy;
                    if (px >= 0 && py >= 0 && px < mapW && py < mapH && seen[px, py]) return true;
                }
            return false;
        }

        // same lookup as MissionCatalog.GetMissionIdxUnlockedByFlag: the mission whose field 17 is the clue flag
        static string ClueMission(string flag)
        {
            try
            {
                foreach (var mi in Chronicler.missions.MissionCatalog.mission)
                {
                    var f = mi.fields != null ? mi.fields.missionField : null;
                    if (f != null && f.Count > 17 && f[17] != null && f[17].strData == flag) return mi.name;
                }
            }
            catch (Exception e) { Log("clue: " + e.Message); }
            return null;
        }

        static bool Has(Player p, string f) { return f != null && p.flags != null && p.flags.HasFlag(f); }

        // private game methods, reached by reflection once
        static Func<int> mageKills;
        static Func<PlayerEquipment, int, bool, int> itemIdx;
        static bool reflTried;

        static void InitReflection()
        {
            reflTried = true;
            var BF = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance
                   | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            try
            {
                var m1 = typeof(PlayerMgr).GetMethod("GetNamedMageKills", BF, null, Type.EmptyTypes, null);
                if (m1 != null) mageKills = (Func<int>)Delegate.CreateDelegate(typeof(Func<int>), m1);
                var m2 = typeof(PlayerEquipment).GetMethod("GetItemIdx", BF, null, new[] { typeof(int), typeof(bool) }, null);
                if (m2 != null) itemIdx = (Func<PlayerEquipment, int, bool, int>)Delegate.CreateDelegate(typeof(Func<PlayerEquipment, int, bool, int>), m2);
            }
            catch (Exception e) { Log("reflection: " + e.Message); }
        }

        // same rules as PlayerPrompts.CanOpen, without its co-op console messages
        static bool CanOpen(Player p, Character c)
        {
            var defs = Bestiary.monsters.MonsterCatalog.monsterDef;
            if (c.monsterIdx < 0 || c.monsterIdx >= defs.Count) return false;
            var d = defs[c.monsterIdx];
            if (d.type == 3 && d.monsterField != null && d.monsterField.Count > 0)
            {
                if (mageKills == null) return false;
                if (mageKills() < d.monsterField[0].iData) return false;
            }
            if (c.lockIdx > -1)
            {
                if (itemIdx == null || p.equipment == null) return false;
                if (itemIdx(p.equipment, c.lockIdx, false) < 0) return false;
            }
            return true;
        }

        // NPCs: every map character that exists right now and whose creature category is NPC (type 0)
        static void RefreshNpcs(Character[] chars)
        {
            var list = new System.Collections.Generic.List<Marker>();
            try
            {
                var defs = Bestiary.monsters.MonsterCatalog.monsterDef;
                if (chars != null && defs != null)
                    foreach (Character ch in chars)
                    {
                        if (ch == null || !ch.exists || ch.mapIdx < 0 || ch.boss || ch.playerIdx > -1) continue;
                        if (ch.monsterIdx < 0 || ch.monsterIdx >= defs.Count || defs[ch.monsterIdx].type != 0) continue;
                        list.Add(new Marker { x = ch.loc.X / Map.H_CELL, y = ch.loc.Y / Map.V_CELL, kind = K_NPC });
                    }
            }
            catch (Exception e) { Log("npcs: " + e.Message); }
            npcMarkers = list.ToArray();
        }

        static void RefreshStates(Player p)
        {
            if (!reflTried) InitReflection();
            foreach (Marker m in markers)
            {
                m.done = Has(p, m.doneFlag);
                m.hidden = (m.hideFlag != null && Has(p, m.hideFlag)) || (m.showFlag != null && !Has(p, m.showFlag))
                           || ((m.kind == K_CHEST || m.kind == K_SACK) && m.done);
                m.canOpen = false;
            }
            // live door characters: CharMgr.character[i].mapIdx is the index of its map entity
            Character[] chars = CharMgr.character;
            RefreshNpcs(chars);
            if (chars == null || markers.Length == 0) return;
            // clues, same rule as the game's interaction prompt (PlayerPrompts.GetCharUse):
            //   usable when its character still has its flag, you are exploring (zone mission, not a hunt)
            //   and clues are allowed; the game clears the flag once the hunt it unlocks is finished
            // states: 0 usable now, 1 not usable right now, 2 used
            var clues = new System.Collections.Generic.Dictionary<int, Marker>();
            bool exploring = false;
            try
            {
                var gs = GameSessionMgr.gameSession;
                var ms = Chronicler.missions.MissionCatalog.mission;
                exploring = gs.activeMission > -1 && gs.activeMission < ms.Count && ms[gs.activeMission].GetMissionType() == 0
                            && NetworkMgr.Instance != null && NetworkMgr.Instance.CanUseClues();
            }
            catch { }
            foreach (Marker m in markers)
                if (m.kind == K_CLUE)
                {
                    bool finished = m.clueMission != null && Has(p, "@misn_" + m.clueMission);
                    m.clueState = finished ? 2 : 1;
                    if (!finished) clues[m.segIdx] = m;
                }
            if (clues.Count > 0)
                foreach (Character ch in chars)
                {
                    Marker m;
                    if (ch == null || ch.mapIdx < 0 || !clues.TryGetValue(ch.mapIdx, out m)) continue;
                    if (ch.flag == null) m.clueState = 2;                     // disabled by the game: used
                    else if (ch.exists && exploring) m.clueState = 0;        // you can interact with it now
                }
            var byIdx = new System.Collections.Generic.Dictionary<int, Marker>();
            foreach (Marker m in markers) if (m.kind == K_DOOR && !m.done) byIdx[m.segIdx] = m;
            if (byIdx.Count == 0) return;
            foreach (Character ch in chars)
            {
                if (ch == null || !ch.exists || ch.mapIdx < 0) continue;
                Marker m;
                if (!byIdx.TryGetValue(ch.mapIdx, out m)) continue;
                try { m.canOpen = CanOpen(p, ch); } catch { m.canOpen = false; }
            }
        }

        static void Build(Map map, XG.GraphicsDevice gd, string path)
        {
            builtFor = map.col;
            mapW = map.xUnits; mapH = map.yUnits;
            seen = new bool[mapW, mapH];
            pixels = new XColor[mapW * mapH];
            zoneKey = Path.GetFileNameWithoutExtension(path ?? "zone");
            foreach (char ch in Path.GetInvalidFileNameChars()) zoneKey = zoneKey.Replace(ch, '_');
            LoadSeen();
            if (xnaTex != null) { try { xnaTex.Dispose(); } catch { } }
            xnaTex = new XG.Texture2D(gd, mapW, mapH, false, XG.SurfaceFormat.Color);
            mapTex = new CommonMonoGame.Texture2DImpl(xnaTex);
            texDirty = true;

            // markers from the entity layer (doors, bosses, NPCs, obelisks)
            var list = new System.Collections.Generic.List<Marker>();
            try
            {
                Layer ent = map.layer[Layer.LAYER_ENTITIES];
                if (ent != null && ent.seg != null)
                    for (int si = 0; si < ent.seg.Length; si++)
                    {
                        Seg s = ent.seg[si];
                        if (s == null || s.texture == null) continue;
                        string t = s.texture;
                        var m = new Marker { x = s.loc.X / Map.H_CELL, y = s.loc.Y / Map.V_CELL, kind = -1, segIdx = si };
                        string flag = null, boss = null;
                        foreach (string raw in (s.strFlag ?? "").Split('\n'))
                        {
                            string l = raw.Trim();
                            int sp = l.IndexOf(' ');
                            if (sp < 0) continue;
                            string k = l.Substring(0, sp), v = l.Substring(sp + 1).Trim();
                            if (k == "flag") flag = v;
                            else if (k == "boss") boss = v;
                            else if (k == "disabledflag") m.hideFlag = v;
                            else if (k == "enabledflag") m.showFlag = v;
                            else if (k == "zip") m.zip = v;
                        }
                        if (t == "checkpoint" || t == "checkmain" || t == "arenacheck") m.kind = K_OBELISK;
                        else if (boss != null) { m.kind = K_BOSS; m.doneFlag = boss; }
                        else if (IsDoor(t) && flag != null) { m.kind = K_DOOR; m.doneFlag = flag; }
                        else if ((t == "zipline" || t == "zipend") && m.zip != null) m.kind = K_ZIP;
                        else if ((t == "chest" || t == "lockbox" || t == "mimic") && flag != null) { m.kind = K_CHEST; m.doneFlag = flag; m.mimic = t == "mimic"; }
                        else if (t == "sack" && flag != null) { m.kind = K_SACK; m.doneFlag = flag; }
                        else if ((t == "mageclue" || t.StartsWith("sideclue")) && flag != null) { m.kind = K_CLUE; m.doneFlag = flag; m.clueMission = ClueMission(flag); }
                        if (m.kind >= 0) list.Add(m);
                    }
            }
            catch (Exception e) { Log("markers: " + e.Message); }
            markers = list.ToArray();
            stateTimer = 99f;
            SnapshotCols();
            var zl = new System.Collections.Generic.List<float[]>();
            var byName = new System.Collections.Generic.Dictionary<string, Marker>();
            foreach (Marker m in markers)
            {
                if (m.kind != K_ZIP) continue;
                Marker other;
                if (byName.TryGetValue(m.zip, out other)) { zl.Add(new[] { other.x, other.y, m.x, m.y }); byName.Remove(m.zip); }
                else byName[m.zip] = m;
            }
            zipLines = zl.ToArray();
            RecolorAll();
        }

        // reveal the area around the player (about two screens wide)
        static void Reveal(int cx, int cy)
        {
            const int RX = 22, RY = 15;
            int x0 = Math.Max(0, cx - RX), x1 = Math.Min(mapW - 1, cx + RX);
            int y0 = Math.Max(0, cy - RY), y1 = Math.Min(mapH - 1, cy + RY);
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                {
                    if (seen[x, y]) continue;
                    seen[x, y] = true;
                    seenDirty = true;
                    pixels[y * mapW + x] = CellColor(builtCol(x, y));
                    texDirty = true;
                }
        }

        static int builtCol(int x, int y) { return ((Map.Col[,])builtFor)[x, y].col; }

        static XColor CellColor(int v)
        {
            switch (v)
            {
                case 0: return new XColor(40, 40, 50, 120);                        // explored empty space
                case 1: case 2: case 3: return new XColor(220, 212, 196, 255);    // walls, slopes
                case 4: case 15: return new XColor(210, 70, 60, 255);             // spikes, poison
                case 5: case 6: case 7: case 8: case 9: case 12: case 13: case 14:
                    return new XColor(120, 175, 225, 255);                         // ledges, platforms
                case 10: case 11: return new XColor(225, 165, 70, 255);           // ladders
                case 20: return new XColor(110, 215, 130, 255);                    // grapple points
                case 21: case 22: return new XColor(250, 235, 150, 255);          // Luna ledges / points
                case 23: return new XColor(95, 225, 225, 255);                    // ether vents
                case 16: case 17: case 18: case 19: return new XColor(160, 160, 160, 255);
                default: return v == 89 ? new XColor(95, 225, 225, 70) : v >= 90 ? new XColor(170, 120, 240, 120) : new XColor(200, 200, 200, 200);
            }
        }
    }
}
