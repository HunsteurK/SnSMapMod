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
        static bool disabled;

        static object builtFor;          // the Map.col array the texture was made from
        static Common.Texture2D mapTex;
        static XG.Texture2D xnaTex;
        static int mapW, mapH;
        const int K_OBELISK = 0, K_BOSS = 1, K_NPC = 2, K_DOOR = 3, K_ZIP = 4, K_CHEST = 5, K_SACK = 6, K_CLUE = 7, K_TOME = 8, K_GRAPPLE = 9;
        class Marker { public float x, y; public int kind, segIdx; public string doneFlag, hideFlag, showFlag, zip; public bool done, hidden, canOpen, mimic; public int clueState; public string clueMission, label; }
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
        const int SW = 4, SH = 3;     // texture pixels per map cell (a cell is 64x48 in game)
        static int texW, texH;
        static int dirtyX0 = int.MaxValue, dirtyY0 = int.MaxValue, dirtyX1 = -1, dirtyY1 = -1;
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
        const int S_zoom = 33;
        const int S_pan = 34;
        const int S_center = 35;
        const int S_tome = 36;
        const int S_fTravel = 37;
        static readonly string[][] STR = {
            new[] { "Map", "M   minimap / map / hide", "N   fog: ", "show all", "explored areas", "Mages visible: ", "Chests left: ", "Sacks: ", "closed door", "can open now", "open", "grapple point", "Luna point", "ether vent", "zipline (2 linked anchors)", "Keys 1-0 work while the map is open", "M: full map", "Obelisks", "Bosses", "NPCs", "Doors and levers", "Mages", "Mages hidden by the hunt", "Unopened chests", "Untaken sacks and pouches", "Mages (tracked only)", "Mages (all)", "Mage clues", "clue available", "clue not available now", "clue already used", "your lost salt", "Your lost salt is in another zone", "zoom", "move", "center", "Tome of Fates", "Grapple, Luna and ether points" },
            new[] { "Carte", "M   mini-carte / carte / masquer", "N   brouillard : ", "tout afficher", "zones explorées", "Mages visibles : ", "Coffres restants : ", "Sacs : ", "porte fermée", "ouvrable maintenant", "ouverte", "point de grappin", "point Luna", "évent d'éther", "tyrolienne (2 ancrages reliés)", "Touches 1 à 0 actives quand la carte est ouverte", "M : carte complète", "Obélisques", "Boss", "PNJ", "Portes et leviers", "Mages", "Mages cachés par la mission", "Coffres pas encore ouverts", "Sacs et bourses pas encore pris", "Mages (traqué seulement)", "Mages (tous)", "Indices de mages", "indice disponible", "indice indisponible pour l'instant", "indice déjà utilisé", "ton sel perdu", "Ton sel perdu est dans une autre zone", "zoom", "déplacer", "centrer", "Tome du destin", "Grappins, points Luna et évents d'éther" },
            new[] { "Mappa", "M   minimappa / mappa / nascondi", "N   nebbia: ", "mostra tutto", "zone esplorate", "Maghi visibili: ", "Forzieri rimasti: ", "Sacchi: ", "porta chiusa", "apribile ora", "aperta", "punto di aggancio", "punto Luna", "sfiato d'etere", "teleferica (2 ancoraggi collegati)", "Tasti 1-0 attivi con la mappa aperta", "M: mappa completa", "Obelischi", "Boss", "PNG", "Porte e leve", "Maghi", "Maghi nascosti dalla caccia", "Forzieri non ancora aperti", "Sacchi e borse non ancora presi", "Maghi (solo quello braccato)", "Maghi (tutti)", "Indizi dei maghi", "indizio disponibile", "indizio non disponibile ora", "indizio già usato", "il tuo sale perduto", "Il tuo sale perduto è in un'altra zona", "zoom", "sposta", "centra", "Tomo del destino", "Rampini, punti Luna e sfiati d'etere" },
            new[] { "Karte", "M   Minikarte / Karte / ausblenden", "N   Nebel: ", "alles zeigen", "erkundete Bereiche", "Sichtbare Magier: ", "Truhen übrig: ", "Säcke: ", "Tür geschlossen", "jetzt zu öffnen", "offen", "Greifpunkt", "Luna-Punkt", "Ätherschlot", "Seilbahn (2 verbundene Anker)", "Tasten 1-0 aktiv, wenn die Karte offen ist", "M: ganze Karte", "Obelisken", "Bosse", "NPCs", "Türen und Hebel", "Magier", "Von der Jagd versteckte Magier", "Ungeöffnete Truhen", "Nicht genommene Säcke und Beutel", "Magier (nur verfolgter)", "Magier (alle)", "Magier-Hinweise", "Hinweis verfügbar", "Hinweis gerade nicht verfügbar", "Hinweis schon benutzt", "dein verlorenes Salz", "Dein verlorenes Salz ist in einem anderen Gebiet", "Zoom", "verschieben", "zentrieren", "Buch des Schicksals", "Greifhaken, Luna-Punkte und Ätherschlote" },
            new[] { "Mapa", "M   minimapa / mapa / ocultar", "N   niebla: ", "mostrar todo", "zonas exploradas", "Magos visibles: ", "Cofres restantes: ", "Sacos: ", "puerta cerrada", "se puede abrir", "abierta", "punto de garfio", "punto Luna", "respiradero de éter", "tirolina (2 anclajes unidos)", "Teclas 1-0 activas con el mapa abierto", "M: mapa completo", "Obeliscos", "Jefes", "PNJ", "Puertas y palancas", "Magos", "Magos ocultos por la cacería", "Cofres sin abrir", "Sacos y bolsas sin recoger", "Magos (solo el rastreado)", "Magos (todos)", "Pistas de magos", "pista disponible", "pista no disponible ahora", "pista ya usada", "tu sal perdida", "Tu sal perdida está en otra zona", "zoom", "mover", "centrar", "Tomo del destino", "Garfios, puntos Luna y respiraderos de éter" },
            new[] { "Mapa", "M   minimapa / mapa / ocultar", "N   névoa: ", "mostrar tudo", "áreas exploradas", "Magos visíveis: ", "Baús restantes: ", "Sacos: ", "porta fechada", "pode abrir agora", "aberta", "ponto de gancho", "ponto Luna", "respiro de éter", "tirolesa (2 âncoras ligadas)", "Teclas 1-0 ativas com o mapa aberto", "M: mapa completo", "Obeliscos", "Chefes", "NPCs", "Portas e alavancas", "Magos", "Magos ocultos pela caçada", "Baús não abertos", "Sacos e bolsas não pegos", "Magos (só o rastreado)", "Magos (todos)", "Pistas de magos", "pista disponível", "pista indisponível agora", "pista já usada", "seu sal perdido", "Seu sal perdido está em outra área", "zoom", "mover", "centralizar", "Tomo do destino", "Ganchos, pontos Luna e respiros de éter" },
            new[] { "マップ", "M   ミニマップ / マップ / 非表示", "N   霧: ", "すべて表示", "探索済み", "見えるメイジ: ", "残りの宝箱: ", "袋: ", "閉じた扉", "今開けられる", "開いた", "グラップルポイント", "ルナポイント", "エーテルの噴出口", "ジップライン (2つのアンカー)", "マップ表示中は1-0キーが使える", "M: 全体マップ", "オベリスク", "ボス", "NPC", "扉とレバー", "メイジ", "狩りで隠れたメイジ", "未開封の宝箱", "未取得の袋", "メイジ (追跡中のみ)", "メイジ (すべて)", "メイジの手がかり", "手がかり あり", "手がかり 今は不可", "手がかり 使用済み", "失ったソルト", "失ったソルトは別のエリアにある", "ズーム", "移動", "中央", "運命の書", "フック・ルナ・エーテル地点" },
            new[] { "地图", "M   小地图 / 地图 / 隐藏", "N   迷雾: ", "全部显示", "已探索区域", "可见法师: ", "剩余宝箱: ", "袋子: ", "门已关闭", "现在可以打开", "已打开", "钩索点", "露娜点", "以太喷口", "滑索 (2个相连的锚点)", "打开地图时可用1-0键", "M: 完整地图", "方尖碑", "首领", "NPC", "门和拉杆", "法师", "被狩猎隐藏的法师", "未打开的宝箱", "未拿取的袋子", "法师 (仅追踪中)", "法师 (全部)", "法师线索", "线索可用", "线索暂不可用", "线索已使用", "丢失的盐", "丢失的盐在其他区域", "缩放", "移动", "居中", "命运之书", "钩爪点、月之点与以太喷口" },
            new[] { "지도", "M   작은 지도 / 지도 / 숨기기", "N   안개: ", "모두 표시", "탐험한 지역", "보이는 마법사: ", "남은 상자: ", "자루: ", "닫힌 문", "지금 열 수 있음", "열림", "갈고리 지점", "루나 지점", "에테르 분출구", "짚라인 (연결된 고정점 2개)", "지도가 열려 있을 때 1-0 키 사용", "M: 전체 지도", "오벨리스크", "보스", "NPC", "문과 레버", "마법사", "사냥에 숨겨진 마법사", "열지 않은 상자", "줍지 않은 자루", "마법사 (추적 중만)", "마법사 (전체)", "마법사 단서", "단서 사용 가능", "단서 지금 사용 불가", "단서 이미 사용함", "잃어버린 소금", "잃어버린 소금은 다른 지역에 있음", "확대", "이동", "중앙", "운명의 서", "갈고리, 루나 지점, 에테르 분출구" },
            new[] { "Карта", "M   мини-карта / карта / скрыть", "N   туман: ", "показать всё", "исследованные зоны", "Видимые маги: ", "Сундуков осталось: ", "Мешков: ", "дверь закрыта", "можно открыть", "открыта", "точка крюка", "точка Луны", "эфирная отдушина", "канатная дорога (2 связанных якоря)", "Клавиши 1-0 работают при открытой карте", "M: полная карта", "Обелиски", "Боссы", "NPC", "Двери и рычаги", "Маги", "Маги, скрытые охотой", "Неоткрытые сундуки", "Невзятые мешки и кошели", "Маги (только отслеживаемый)", "Маги (все)", "Улики магов", "улика доступна", "улика сейчас недоступна", "улика уже использована", "потерянная соль", "Потерянная соль в другой зоне", "масштаб", "сдвиг", "центр", "Книга судеб", "Крюки, точки Луны и эфирные выходы" },
            new[] { "Mapa", "M   minimapa / mapa / ukryj", "N   mgła: ", "pokaż wszystko", "zbadane obszary", "Widoczni magowie: ", "Pozostałe skrzynie: ", "Worki: ", "drzwi zamknięte", "można otworzyć", "otwarte", "punkt haka", "punkt Luny", "otwór eteru", "tyrolka (2 połączone kotwice)", "Klawisze 1-0 działają przy otwartej mapie", "M: pełna mapa", "Obeliski", "Bossowie", "NPC", "Drzwi i dźwignie", "Magowie", "Magowie ukryci przez polowanie", "Nieotwarte skrzynie", "Niezabrane worki i sakiewki", "Magowie (tylko tropiony)", "Magowie (wszyscy)", "Wskazówki magów", "wskazówka dostępna", "wskazówka teraz niedostępna", "wskazówka już użyta", "utracona sól", "Utracona sól jest w innym obszarze", "zoom", "przesuń", "wyśrodkuj", "Księga przeznaczenia", "Haki, punkty Luny i wyloty eteru" },
            new[] { "地圖", "M   小地圖 / 地圖 / 隱藏", "N   迷霧: ", "全部顯示", "已探索區域", "可見法師: ", "剩餘寶箱: ", "袋子: ", "門已關閉", "現在可以打開", "已打開", "鉤索點", "露娜點", "以太噴口", "滑索 (2個相連的錨點)", "打開地圖時可用1-0鍵", "M: 完整地圖", "方尖碑", "首領", "NPC", "門和拉桿", "法師", "被狩獵隱藏的法師", "未打開的寶箱", "未拿取的袋子", "法師 (僅追蹤中)", "法師 (全部)", "法師線索", "線索可用", "線索暫不可用", "線索已使用", "遺失的鹽", "遺失的鹽在其他區域", "縮放", "移動", "置中", "命運之書", "鉤爪點、月之點與以太噴口" },
        };
        static string T(int key)
        {
            int lang = Game1.language;
            string[] row = lang >= 0 && lang < STR.Length ? STR[lang] : STR[0];
            return row[key];
        }

        // filters, toggled with 1..6 while the full map is open, remembered between sessions
        const int F_OBELISK = 0, F_BOSS = 1, F_NPC = 2, F_DOOR = 3, F_MAGE = 4, F_CHEST = 5, F_SACK = 6, F_CLUE = 7, F_TOME = 8, F_TRAVEL = 9;
        // key 5 cycles: 0 = only the mage the game tracks (default), 1 = all mages, 2 = none
        static int mageMode = 0;
        static bool[] show = { true, true, true, true, true, true, false, true, true, true };
        static readonly int[] FILTER_NAMES = { S_fObelisk, S_fBoss, S_fNpc, S_fDoor, S_fMage, S_fChest, S_fSack, S_fClue, S_tome, S_fTravel };
        static readonly string[] FILTER_KEY_NAMES = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "0" };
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
        static bool revealAll;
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

        const float ZOOM_STEP = 1.25f;
        static float fullZoom = 1f, fullCx, fullCy;
        static bool centerOnOpen, wheelInit;
        static int lastWheel;
        static readonly RasterizerState CLIP = new RasterizerState { CullMode = CullMode.None, ScissorTestEnable = true };

        public static bool Paused;
        static bool dragging, padRt, padLt, padRs, padA, mouseLeft, cursorShown;
        static float cursorX, cursorY;
        static int pressHit = -1, vpW = 1920, vpH = 1080;

        // clickable legend rows, rebuilt each time the legend is drawn: 0-9 filters, 100 fog
        const int HIT_FOG = 100;
        static readonly System.Collections.Generic.List<Rectangle> hitRects = new System.Collections.Generic.List<Rectangle>();
        static readonly System.Collections.Generic.List<int> hitIds = new System.Collections.Generic.List<int>();

        static int HitTest(int x, int y)
        {
            for (int i = 0; i < hitRects.Count; i++)
            {
                Rectangle r = hitRects[i];
                if (x >= r.X && x < r.X + r.Width && y >= r.Y && y < r.Y + r.Height) return hitIds[i];
            }
            return -1;
        }

        static void Activate(int id)
        {
            if (id == HIT_FOG) { revealAll = !revealAll; if (pixels != null) RecolorAll(); return; }
            if (id < 0 || id >= show.Length) return;
            if (id == F_MAGE) { mageMode = (mageMode + 1) % 3; show[F_MAGE] = mageMode != 2; }
            else show[id] = !show[id];
            if (id == F_TRAVEL && pixels != null) RecolorAll();
            SaveSettings();
        }

        static bool Hover(Rectangle r)
        {
            return cursorShown && cursorX >= r.X && cursorX < r.X + r.Width && cursorY >= r.Y && cursorY < r.Y + r.Height;
        }

        // the game's own menu cursor (same sprite, angle and size as ProjectMage.config.MouseMgr.Draw)
        static void DrawCursor(SpriteBatch sb, Common.Texture2D white, float ui)
        {
            if (!cursorShown) return;
            Common.Texture2D tex = Menumancer.UIFormat.UIRender.interfaceTex;
            if (tex == null) return;
            sb.Draw(tex, new Vector2(cursorX, cursorY), new Rectangle(128, 320, 128, 128), Color.White,
                    3.926991f, new Vector2(126f, 64f), ui * 0.5f, SpriteEffects.None, 1f);
        }

        static int lastMouseX, lastMouseY;
        static float dragX, dragY;

        // never pause online (lobby, invaders, allies, remote co-op) or with a second local player
        static bool SafeToPause()
        {
            try
            {
                var n = NetworkMgr.Instance;
                if (n != null && (n.IsInLobby() || n.IsRemoteCoopMode() || n.IsInvader() || n.HasInvaders() || n.HasDawnlightAlly())) return false;
                int active = 0;
                foreach (Player q in PlayerMgr.player) if (q != null && q.active) active++;
                return active <= 1;
            }
            catch { return false; }
        }

        static float Clamp(float v, float lo, float hi) { return v < lo ? lo : v > hi ? hi : v; }

        // restart the sprite batch with everything clipped to r (scissor test)
        static void BeginClipped(SpriteBatch sb, Game1 game, Rectangle r)
        {
            sb.End();
            XG.Viewport vp = game.GraphicsDevice.Viewport;
            int x0 = Math.Max(0, r.X), y0 = Math.Max(0, r.Y);
            int x1 = Math.Min(vp.Width, r.X + r.Width), y1 = Math.Min(vp.Height, r.Y + r.Height);
            game.GraphicsDevice.ScissorRectangle = new Microsoft.Xna.Framework.Rectangle(x0, y0, Math.Max(0, x1 - x0), Math.Max(0, y1 - y0));
            sb.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, SamplerState.PointClamp, DepthStencilState.None, CLIP, null, null);
        }

        static void EndClipped(SpriteBatch sb, Game1 game)
        {
            sb.End();
            sb.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, SamplerState.PointClamp, DepthStencilState.None, null, null, null);
        }

        // a translated line that starts with the default key letter ("M   ...") shows the real binding instead
        static string KeyText(int str, int action)
        {
            string t = T(str);
            return t.Length > 0 ? MapConfig.Name(action) + t.Substring(1) : t;
        }

        public static void LogPublic(string msg) { Log(msg); }

        public static int MainPad()
        {
            try
            {
                var s = GameSessionMgr.gameSession;
                Player p = PlayerMgr.player[s.mainPlayerIdx];
                return p != null && p.inputProfile != null ? p.inputProfile.gamepadIdx : 0;
            }
            catch { return 0; }
        }

        static void DrawInner()
        {
            Paused = false;
            time += 1f / 60f;
            Game1 game = Game1.Instance;
            if (game == null) return;

            // --- keys (rebindable: see MapConfig), only when the game window has focus
            MapConfig.BeginFrame(game.IsActive);
            if (MapConfig.Pressed(MapConfig.A_TOGGLE)) { mode = (mode + 1) % 3; justOpened = true; if (mode == MODE_FULL) centerOnOpen = true; }
            if (MapConfig.Pressed(MapConfig.A_REVEAL) && mode != MODE_OFF) { revealAll = !revealAll; if (pixels != null) RecolorAll(); }
            if (!settingsLoaded) LoadSettings();
            for (int i = 0; i < FILTER_KEY_NAMES.Length; i++)
            {
                if (MapConfig.Pressed(MapConfig.A_FILTER0 + i) && mode == MODE_FULL) Activate(i);
            }
            int zoomSteps = (MapConfig.Pressed(MapConfig.A_ZOOM_IN) ? 1 : 0) - (MapConfig.Pressed(MapConfig.A_ZOOM_OUT) ? 1 : 0);
            {
                int wheel = 0;
                try { wheel = XI.Mouse.GetState().ScrollWheelValue; } catch { }
                if (game.IsActive && mode == MODE_FULL && MapConfig.WheelZoom.Value && wheelInit) zoomSteps += Math.Sign(wheel - lastWheel);
                lastWheel = wheel; wheelInit = true;
            }
            bool centerKey = MapConfig.Pressed(MapConfig.A_CENTER);
            float panX = (MapConfig.Held(MapConfig.A_PAN_RIGHT) ? 1 : 0) - (MapConfig.Held(MapConfig.A_PAN_LEFT) ? 1 : 0);
            float panY = (MapConfig.Held(MapConfig.A_PAN_DOWN) ? 1 : 0) - (MapConfig.Held(MapConfig.A_PAN_UP) ? 1 : 0);
            // full map: pause (solo only), mouse drag and gamepad
            Paused = mode == MODE_FULL && MapConfig.PauseGame.Value && SafeToPause();
            dragX = dragY = 0f;
            if (mode != MODE_FULL) { cursorShown = false; dragging = false; pressHit = -1; hoverOn = false; }
            // mouse: cursor, clicks on the legend, drag to move the zoomed map
            if (mode == MODE_FULL && game.IsActive)
            {
                XI.MouseState ms = XI.Mouse.GetState();
                if (ms.X != lastMouseX || ms.Y != lastMouseY) { cursorShown = true; cursorX = ms.X; cursorY = ms.Y; }
                bool left = ms.LeftButton == XI.ButtonState.Pressed, right = ms.RightButton == XI.ButtonState.Pressed;
                if (left && !mouseLeft) { pressHit = HitTest(ms.X, ms.Y); cursorShown = true; cursorX = ms.X; cursorY = ms.Y; }
                if (!left && mouseLeft && pressHit >= 0 && HitTest(ms.X, ms.Y) == pressHit) Activate(pressHit);
                if (!left) pressHit = -1;
                bool drag = Paused && MapConfig.MouseDrag.Value && (right || (left && pressHit < 0));
                if (drag && dragging) { dragX = ms.X - lastMouseX; dragY = ms.Y - lastMouseY; }
                dragging = drag; mouseLeft = left; lastMouseX = ms.X; lastMouseY = ms.Y;
            }
            else { dragging = false; mouseLeft = false; }
            // gamepad (only while the game is paused, so the stick does not also move your character)
            if (mode == MODE_FULL && Paused && game.IsActive && MapConfig.PadControls.Value)
            {
                var gps = GlobalInputMgr.gps;
                int pad = MainPad();
                if (gps != null && pad >= 0 && pad < gps.Length)
                {
                    Common.GamePadState gp = gps[pad];
                    Common.Vector2 st = gp.ThumbSticks.Left;
                    if (Math.Abs(st.X) > 0.25f) panX += st.X;
                    if (Math.Abs(st.Y) > 0.25f) panY -= st.Y;
                    if (gp.DPad.Left == Common.ButtonState.Pressed) panX -= 1;
                    if (gp.DPad.Right == Common.ButtonState.Pressed) panX += 1;
                    if (gp.DPad.Up == Common.ButtonState.Pressed) panY -= 1;
                    if (gp.DPad.Down == Common.ButtonState.Pressed) panY += 1;
                    // right stick: cursor, A: click
                    Common.Vector2 rs2 = gp.ThumbSticks.Right;
                    if (Math.Abs(rs2.X) > 0.2f || Math.Abs(rs2.Y) > 0.2f)
                    {
                        if (!cursorShown) { cursorX = vpW / 2f; cursorY = vpH / 2f; }
                        float sp = 900f * vpH / 1080f / 60f;
                        cursorX = Clamp(cursorX + rs2.X * sp, 0, vpW - 1); cursorY = Clamp(cursorY - rs2.Y * sp, 0, vpH - 1);
                        cursorShown = true;
                    }
                    bool aBtn = gp.Buttons.A == Common.ButtonState.Pressed;
                    if (aBtn && !padA && cursorShown) { int hit = HitTest((int)cursorX, (int)cursorY); if (hit >= 0) Activate(hit); }
                    padA = aBtn;
                    bool rt = gp.Triggers.Right > 0.5f, lt = gp.Triggers.Left > 0.5f, rs = gp.Buttons.RightStick == Common.ButtonState.Pressed;
                    if (rt && !padRt) zoomSteps++;
                    if (lt && !padLt) zoomSteps--;
                    if (rs && !padRs) centerKey = true;
                    padRt = rt; padLt = lt; padRs = rs;
                }
            }
            panX = Clamp(panX, -1f, 1f); panY = Clamp(panY, -1f, 1f);
            if (mode == MODE_MINI && zoomSteps != 0)
                MapConfig.MiniZoom.Value = Clamp(MapConfig.MiniZoom.Value * (float)Math.Pow(ZOOM_STEP, zoomSteps), 0.5f, 4f);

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
            if (texDirty && mode != MODE_OFF && (uploadTimer > 0.1f || justOpened)) { UploadDirty(); texDirty = false; uploadTimer = 0; }
            justOpened = false;
            saveTimer += 1f / 60f;
            if (saveTimer > 15f) { saveTimer = 0; SaveSeen(); }

            if (mode == MODE_OFF || GameState.hideHUD) return;
            texts.Clear();

            XG.Viewport vp = game.GraphicsDevice.Viewport;
            float ui = vp.Height / 1080f;
            vpW = vp.Width; vpH = vp.Height;
            SpriteBatch sb = SpriteTools.sprite;
            Common.Texture2D white = Game1.nullTex;

            // our own batch with point sampling so 1-cell walls stay sharp
            SpriteTools.End();
            sb.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, SamplerState.PointClamp,
                     DepthStencilState.None, null, null, null);

            const float CW = 4f, CH = 3f; // a cell is 64x48 in game: keep 4:3
            if (mode == MODE_FULL)
            {
                bool legend = MapConfig.Legend.Value;
                int panelW = (int)(560 * ui), margin = (int)(24 * ui);
                int areaX = legend ? panelW + margin * 2 : margin, areaW = vp.Width - areaX - margin;
                int areaY = (int)(vp.Height * 0.04f), areaH = vp.Height - areaY * 2;
                float fit = Math.Min(areaW / (mapW * CW), areaH / (mapH * CH));

                if (zoomSteps != 0)
                {
                    if (fullZoom <= 1.001f && zoomSteps > 0) { fullCx = px; fullCy = py; } // first zoom: on the player
                    fullZoom = Clamp(fullZoom * (float)Math.Pow(ZOOM_STEP, zoomSteps), 1f, 12f);
                }
                if (centerOnOpen || centerKey) { fullCx = px; fullCy = py; centerOnOpen = false; }
                float cpx = CW * fit * fullZoom, cpy = CH * fit * fullZoom;
                float vwF = areaW / cpx, vhF = areaH / cpy;
                float panSpeed = 0.9f / 60f;  // part of the view per frame
                fullCx += panX * vwF * panSpeed - dragX / cpx; fullCy += panY * vhF * panSpeed - dragY / cpy;
                float ox0 = mapW <= vwF ? (mapW - vwF) / 2f : Clamp(fullCx - vwF / 2f, 0f, mapW - vwF);
                float oy0 = mapH <= vhF ? (mapH - vhF) / 2f : Clamp(fullCy - vhF / 2f, 0f, mapH - vhF);
                if (mapW > vwF) fullCx = ox0 + vwF / 2f;
                if (mapH > vhF) fullCy = oy0 + vhF / 2f;
                float ox = areaX - ox0 * cpx, oy = areaY - oy0 * cpy;
                var area = new Rectangle(areaX, areaY, areaW, areaH);
                bool zoomed = fullZoom > 1.001f;
                hoverOn = cursorShown && cursorX >= areaX && cursorX < areaX + areaW && cursorY >= areaY && cursorY < areaY + areaH;
                hoverDist = float.MaxValue; hoverTitle = null; hoverInfo = null;

                sb.Draw(white, new Rectangle(0, 0, vp.Width, vp.Height), new Color(0, 0, 0, (int)(255 * MapConfig.FullBackground.Value)));
                if (legend) DrawLegend(sb, white, margin, margin, panelW, ui);
                else { hitRects.Clear(); hitIds.Clear(); }
                {
                    Rectangle fr = zoomed ? area : new Rectangle((int)Math.Round(ox), (int)Math.Round(oy), (int)Math.Round(mapW * cpx), (int)Math.Round(mapH * cpy));
                    sb.Draw(white, fr, new Color(12, 10, 16, 170));
                    Frame(sb, white, fr, ui, 255);
                }
                if (zoomed)
                {
                    Text("x" + fullZoom.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture),
                         areaX + areaW - 10 * ui, areaY + 8 * ui, new Color(230, 222, 205, 220), 0.6f * ui, 2);
                }
                BeginClipped(sb, game, area);
                int c0 = Math.Max(0, (int)Math.Floor(ox0)), r0 = Math.Max(0, (int)Math.Floor(oy0));
                int c1 = Math.Min(mapW, (int)Math.Ceiling(ox0 + vwF)), r1 = Math.Min(mapH, (int)Math.Ceiling(oy0 + vhF));
                if (c1 > c0 && r1 > r0)
                    sb.Draw(mapTex, new Rectangle((int)Math.Round(ox + c0 * cpx), (int)Math.Round(oy + r0 * cpy),
                                                  (int)Math.Round((c1 - c0) * cpx), (int)Math.Round((r1 - r0) * cpy)),
                            new Rectangle(c0 * SW, r0 * SH, (c1 - c0) * SW, (r1 - r0) * SH), Color.White);
                Rectangle? box = zoomed ? area : (Rectangle?)null;
                DrawMarkers(sb, white, ox, oy, cpx, cpy, ox0, oy0, ox0 + vwF, oy0 + vhF, ui);
                DrawMages(sb, white, ox, oy, cpx, cpy, ox0, oy0, ox0 + vwF, oy0 + vhF, ui, box);
                DrawSalt(sb, white, ox, oy, cpx, cpy, ox0, oy0, ox0 + vwF, oy0 + vhF, ui, box);
                DrawPlayer(sb, white, ox + px * cpx, oy + py * cpy, ui);
            }
            else
            {
                // corner minimap: a window of cells around the player
                float zm = MapConfig.MiniZoom.Value;
                float vw = 64f / zm, vh = 48f / zm;
                float sx0 = px - vw / 2f, sy0 = py - vh / 2f;
                int boxW = (int)(380 * ui * MapConfig.MiniSize.Value), boxH = (int)(boxW * (48f * CH) / (64f * CW));
                int corner = Array.IndexOf(MapConfig.CORNERS, MapConfig.MiniCorner.Value);
                if (corner < 0) corner = 0;
                bool right = corner == 0 || corner == 2, top = corner < 2;
                int edge = (int)(30 * ui), hintH = MapConfig.MiniHint.Value ? (int)(36 * ui) : 0;
                int bx = right ? vp.Width - boxW - edge : edge;
                int by = top ? edge : vp.Height - boxH - edge - hintH;
                float op = MapConfig.MiniOpacity.Value;
                sb.Draw(white, new Rectangle(bx, by, boxW, boxH), new Color(12, 10, 16, (int)(215 * op)));
                Frame(sb, white, new Rectangle(bx, by, boxW, boxH), ui, (int)(255 * op));
                var mbox = new Rectangle(bx, by, boxW, boxH);
                BeginClipped(sb, game, mbox);
                float sx = boxW / vw, sy = boxH / vh;
                float ox = bx - sx0 * sx, oy = by - sy0 * sy;
                int c0 = Math.Max(0, (int)Math.Floor(sx0)), r0 = Math.Max(0, (int)Math.Floor(sy0));
                int c1 = Math.Min(mapW, (int)Math.Ceiling(sx0 + vw)), r1 = Math.Min(mapH, (int)Math.Ceiling(sy0 + vh));
                if (c1 > c0 && r1 > r0)
                    sb.Draw(mapTex, new Rectangle((int)Math.Round(ox + c0 * sx), (int)Math.Round(oy + r0 * sy),
                                                  (int)Math.Round((c1 - c0) * sx), (int)Math.Round((r1 - r0) * sy)),
                            new Rectangle(c0 * SW, r0 * SH, (c1 - c0) * SW, (r1 - r0) * SH), Color.White * op);
                DrawMarkers(sb, white, ox, oy, sx, sy, sx0, sy0, sx0 + vw, sy0 + vh, ui);
                DrawPlayer(sb, white, ox + px * sx, oy + py * sy, ui);
                EndClipped(sb, game);
                // edge arrows sit on the frame: drawn without clipping
                DrawMages(sb, white, ox, oy, sx, sy, sx0, sy0, sx0 + vw, sy0 + vh, ui, mbox);
                DrawSalt(sb, white, ox, oy, sx, sy, sx0, sy0, sx0 + vw, sy0 + vh, ui, mbox);
                if (MapConfig.MiniHint.Value)
                    Text(KeyText(S_miniHint, MapConfig.A_TOGGLE), right ? bx + boxW : bx, by + boxH + 8 * ui,
                         new Color(230, 222, 205, 220), 0.6f * ui, right ? 2 : 0);
            }

            sb.End();
            SpriteTools.BeginAlpha(); // give the HUD its batch back; the game ends it itself
            foreach (TextItem t in texts)
                // the game's font draws from the baseline (glyph cell origin at 48 of 64, half scale): move to top-aligned
                Menumancer.hud.Text.DrawText(new System.Text.StringBuilder(t.s), new Vector2(t.x, t.y + 24f * t.size), t.col, t.size, t.align);
            texts.Clear();
            if (mode == MODE_FULL) { DrawTooltip(sb, white, ui); DrawCursor(sb, white, ui); } // above the texts, in the HUD batch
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
        // the in-game name of a creature or object, in the game language (null when unknown)
        static string TitleOf(string monster)
        {
            try
            {
                if (string.IsNullOrEmpty(monster)) return null;
                Bestiary.monsters.MonsterDef d = null;
                foreach (var md in Bestiary.monsters.MonsterCatalog.monsterDef)
                    if (md != null && string.Equals(md.name, monster, StringComparison.OrdinalIgnoreCase)) { d = md; break; }
                if (d == null || d.title == null || d.title.Length == 0 || Placeholder(d.title[0])) return null;
                int lang = Game1.language;
                if (lang >= 0 && lang < d.title.Length && !string.IsNullOrEmpty(d.title[lang]) && !Placeholder(d.title[lang])) return d.title[lang];
                if (!string.IsNullOrEmpty(d.title[0])) return d.title[0];
            }
            catch { }
            return null;
        }

        static string LootTitle(string loot)
        {
            try
            {
                int i = LootHero.loot.LootCatalog.GetLootIdxOrNegative(loot);
                if (i < 0) return null;
                var t = LootHero.loot.LootCatalog.lootDef[i].title;
                int lang = Game1.language;
                if (t != null && lang >= 0 && lang < t.Length && !string.IsNullOrEmpty(t[lang])) return t[lang];
                return t != null && t.Length > 0 ? t[0] : null;
            }
            catch { return null; }
        }

        // unnamed objects keep the editor's "New Monster" title
        static bool Placeholder(string t)
        {
            if (string.IsNullOrEmpty(t)) return true;
            string l = t.ToLowerInvariant();
            return l.StartsWith("new monster") || l.StartsWith("nuevo monstr") || l.StartsWith("novo monstr") || l.StartsWith("neues monster")
                || l.StartsWith("nouveau monstre") || l.StartsWith("nuovo mostro");
        }

        // ---- tooltip: what is under the cursor on the full map ----
        static bool hoverOn;
        static float hoverDist;
        static string hoverTitle, hoverInfo;
        static Color hoverCol;

        static void Consider(float x, float y, float radius, string title, string info, Color col)
        {
            if (!hoverOn || string.IsNullOrEmpty(title)) return;
            float dx = cursorX - x, dy = cursorY - y, d = dx * dx + dy * dy;
            if (d > radius * radius || d >= hoverDist) return;
            hoverDist = d; hoverTitle = title; hoverInfo = info; hoverCol = col;
        }

        static void DrawTooltip(SpriteBatch sb, Common.Texture2D white, float ui)
        {
            if (!hoverOn || hoverTitle == null) return;
            float ts = 0.66f * ui, ts2 = 0.56f * ui;
            float w1 = TextWidth(hoverTitle, ts), w2 = hoverInfo != null ? TextWidth(hoverInfo, ts2) : 0f;
            int pad = (int)(12 * ui);
            int w = (int)Math.Max(w1, w2) + pad * 2, h = (int)((hoverInfo != null ? 64 : 38) * ui);
            // the game cursor reaches about 50 px right and down from its tip: keep the box clear of it
            int x = (int)(cursorX + 58 * ui), y = (int)(cursorY + 22 * ui);
            if (x + w > vpW - 8) x = (int)(cursorX - 16 * ui) - w;
            if (y + h > vpH - 8) y = vpH - 8 - h;
            sb.Draw(white, new Rectangle(x, y, w, h), new Color(14, 12, 18, 240));
            Frame(sb, white, new Rectangle(x, y, w, h), ui * 0.6f, 255);
            Menumancer.hud.Text.DrawText(new System.Text.StringBuilder(hoverTitle), new Vector2(x + pad, y + 6 * ui + 31f * ts), hoverCol, ts, 0);
            if (hoverInfo != null)
                Menumancer.hud.Text.DrawText(new System.Text.StringBuilder(hoverInfo), new Vector2(x + pad, y + 34 * ui + 31f * ts2), new Color(200, 192, 176, 255), ts2, 0);
        }

        static float TextWidth(string str, float size)
        {
            try
            {
                Player p = PlayerMgr.player[GameSessionMgr.gameSession.mainPlayerIdx];
                return Menumancer.hud.Text.GetStringSpace(new System.Text.StringBuilder(str), size, p, 0);
            }
            catch { return str.Length * 22f * size; }
        }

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

        const int K_MAGE_SYMBOL = 100; // legend only
        static readonly string[] QMARK = { ".###.", "#...#", "....#", "...#.", "..#..", ".....", "..#.." };
        static readonly int[] FILTER_SYMBOL = { K_OBELISK, K_BOSS, K_NPC, K_DOOR, K_MAGE_SYMBOL, K_CHEST, K_SACK, K_CLUE, K_TOME, K_GRAPPLE };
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
                    Consider(x, y, b * 1.6f, m.name, null, new Color(225, 190, 255, 255));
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
                Consider(x, y, b * 1.8f, T(S_salt), label, SALT_COL);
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
            float line = 34 * ui, ts = 0.7f * ui;
            float ly = 7 * ui; // the game font sits high: lower the labels to the middle of the icons
            int sr = Math.Max(4, (int)(8 * ui));
            var ink = new Color(235, 228, 212, 255);
            var dim = new Color(150, 145, 135, 200);
            int rows = 4 + FILTER_NAMES.Length + 15;
            int h = (int)(rows * line + 30 * ui);
            sb.Draw(white, new Rectangle(x, y, w, h), new Color(14, 12, 18, 235));
            Frame(sb, white, new Rectangle(x, y, w, h), ui, 255);
            float tx = x + 22 * ui, cy = y + 16 * ui;

            Text(T(S_title), tx, cy + ly, ink, 0.95f * ui, 0); cy += line * 1.3f;
            Text(KeyText(S_keyM, MapConfig.A_TOGGLE), tx, cy + ly, ink, ts, 0); cy += line;
            hitRects.Clear(); hitIds.Clear();
            {
                var r = new Rectangle(x + 4, (int)cy - 2, w - 8, (int)line);
                hitRects.Add(r); hitIds.Add(HIT_FOG);
                if (Hover(r)) sb.Draw(white, r, new Color(255, 240, 200, 28));
            }
            Text(KeyText(S_keyN, MapConfig.A_REVEAL) + (revealAll ? T(S_fogAll) : T(S_fogExplored)), tx, cy + ly, ink, ts, 0); cy += line * 1.4f;

            Color[] sw = { new Color(235, 185, 70, 255), new Color(235, 50, 40, 255), new Color(90, 215, 235, 255),
                           new Color(245, 165, 40, 255), MAGE_COL, CHEST_COL, SACK_COL, CLUE_COLS[0] };
            for (int i = 0; i < FILTER_NAMES.Length; i++)
            {
                var rowR = new Rectangle(x + 4, (int)cy - 2, w - 8, (int)line);
                hitRects.Add(rowR); hitIds.Add(i);
                if (Hover(rowR)) sb.Draw(white, rowR, new Color(255, 240, 200, 28));
                DrawSymbol(sb, white, FILTER_SYMBOL[i], (int)(tx + 40 * ui), (int)(cy + line / 2), sr, FILTER_SYMBOL[i] == K_DOOR ? 1 : 0, show[i] ? 1f : 0.3f);
                Text(MapConfig.Name(MapConfig.A_FILTER0 + i), tx, cy + ly, ink, ts, 0);
                int label = i == F_MAGE ? (mageMode == 0 ? S_fMageTracked : mageMode == 1 ? S_fMageAll : S_fMage) : FILTER_NAMES[i];
                Text(T(label), tx + 64 * ui, cy + ly, show[i] ? ink : dim, ts, 0);
                cy += line;
            }
            int present = 0;
            for (int i = 0; i < mageCount; i++) if (MageVisible(mageDots[i])) present++;
            int chests = 0, sacks = 0;
            foreach (Marker m in markers) { if (m.hidden) continue; if (m.kind == K_CHEST) chests++; else if (m.kind == K_SACK) sacks++; }
            Text(T(S_mages) + present + "   " + T(S_chests) + chests + "   " + T(S_sacks) + sacks, tx, cy + 4 * ui + ly, dim, 0.58f * ui, 0); cy += line * 1.4f;

            // door colours
            Color[] dc = { new Color(230, 55, 45, 255), new Color(245, 165, 40, 255), new Color(70, 215, 95, 255) };
            string[] dn = { T(S_doorClosed), T(S_doorOpenable), T(S_doorOpen) };
            for (int i = 0; i < 3; i++)
            {
                DrawSymbol(sb, white, K_DOOR, (int)(tx + 9 * ui), (int)(cy + line / 2), sr, i, 1f);
                Text(dn[i], tx + 34 * ui, cy + ly, ink, ts, 0);
                cy += line;
            }
            cy += line * 0.4f;
            Color[] tc = { new Color(110, 215, 130, 255), new Color(250, 235, 150, 255), new Color(95, 225, 225, 255), ZIP_COL };
            string[] tn = { T(S_grapple), T(S_luna), T(S_ether), T(S_zip) };
            for (int i = 0; i < 4; i++)
            {
                int bs = (int)(14 * ui);
                if (i == 3) DrawSymbol(sb, white, K_ZIP, (int)(tx + 9 * ui), (int)(cy + line / 2), sr, 0, 1f);
                else if (i == 0) DrawSymbol(sb, white, K_GRAPPLE, (int)(tx + 9 * ui), (int)(cy + line / 2), sr, 0, 1f);
                else sb.Draw(white, new Rectangle((int)(tx + 2 * ui), (int)(cy + line / 2 - bs / 2), bs, bs), tc[i]);
                Text(tn[i], tx + 34 * ui, cy + ly, ink, ts, 0);
                cy += line;
            }
            string[] cn = { T(S_clueAvail), T(S_clueLater), T(S_clueUsed) };
            for (int i = 0; i < 3; i++)
            {
                DrawSymbol(sb, white, K_CLUE, (int)(tx + 9 * ui), (int)(cy + line / 2), sr, i, 1f);
                Text(cn[i], tx + 34 * ui, cy + ly, ink, ts, 0);
                cy += line;
            }
            {
                float smx, smy; long samt;
                int sst = SaltState(out smx, out smy, out samt);
                Diamond(sb, white, (int)(tx + 9 * ui), (int)(cy + line / 2), (int)(13 * ui), SALT_COL);
                string sl = sst < 0 ? T(S_saltElsewhere) : T(S_salt);
                if (sst != 0) sl += "  (" + samt.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(",", " ") + ")";
                Text(sl, tx + 34 * ui, cy + ly, sst != 0 ? SALT_COL : ink, ts, 0);
                cy += line;
            }
            Text(T(S_keysHint), tx, cy + 6 * ui + ly, dim, 0.58f * ui, 0); cy += line * 0.8f;
            Text(MapConfig.Name(MapConfig.A_ZOOM_IN) + " / " + MapConfig.Name(MapConfig.A_ZOOM_OUT) + "  " + T(S_zoom) + "    "
                 + MapConfig.Name(MapConfig.A_CENTER) + "  " + T(S_center), tx, cy + 6 * ui + ly, dim, 0.58f * ui, 0); cy += line * 0.8f;
            Text(MapConfig.Name(MapConfig.A_PAN_UP, true) + " " + MapConfig.Name(MapConfig.A_PAN_DOWN, true) + " " + MapConfig.Name(MapConfig.A_PAN_LEFT, true) + " "
                 + MapConfig.Name(MapConfig.A_PAN_RIGHT, true) + "  " + T(S_pan), tx, cy + 6 * ui + ly, dim, 0.58f * ui, 0);
        }

        static string SettingsFile() { return Path.Combine(Dir(), "filters_v4.txt"); }

        static void LoadSettings()
        {
            settingsLoaded = true;
            try
            {
                // v4: 10 filters + mage mode; v3 (before tomes and traversal points): 8 filters + mage mode
                string f4 = SettingsFile(), f3 = Path.Combine(Dir(), "filters_v3.txt");
                int n = File.Exists(f4) ? show.Length : File.Exists(f3) ? 8 : -1;
                if (n < 0) return;
                string v = File.ReadAllText(n == 8 ? f3 : f4).Trim();
                for (int i = 0; i < n && i < v.Length; i++) show[i] = v[i] == '1';
                if (v.Length > n && v[n] >= '0' && v[n] <= '2') mageMode = v[n] - '0';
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
            int[] order = { K_GRAPPLE, K_SACK, K_ZIP, K_CHEST, K_DOOR, K_CLUE, K_NPC, K_OBELISK, K_TOME, K_BOSS };
            for (int pass = 0; pass < order.Length; pass++)
            {
                int kind = order[pass];
                foreach (Marker m in (kind == K_NPC ? npcMarkers : markers))
                {
                    if (m.kind != kind || m.hidden) continue;
                    int fi = kind == K_OBELISK ? F_OBELISK : kind == K_BOSS ? F_BOSS : kind == K_NPC ? F_NPC : kind == K_ZIP ? -1
                              : kind == K_CHEST ? F_CHEST : kind == K_SACK ? F_SACK : kind == K_CLUE ? F_CLUE : kind == K_TOME ? F_TOME : kind == K_GRAPPLE ? F_TRAVEL : F_DOOR;
                    if (fi >= 0 && !show[fi]) continue;
                    if (!Revealed(m.x, m.y)) continue; // only where the map has been explored (N shows all)
                    if (m.x < minX || m.x >= maxX || m.y < minY || m.y >= maxY) continue;
                    int x = (int)(ox + m.x * sx), y = (int)(oy + m.y * sy);
                    int st = kind == K_DOOR ? (m.done ? 2 : m.canOpen ? 1 : 0) : kind == K_CLUE ? m.clueState : kind == K_BOSS ? (m.done ? 1 : 0) : 0;
                    DrawSymbol(sb, white, kind, x, y, r, st, 1f);
                    if (hoverOn) ConsiderMarker(m, kind, st, x, y, r);
                }
            }
        }

        static void ConsiderMarker(Marker m, int kind, int st, int x, int y, int r)
        {
            var ink = new Color(235, 228, 212, 255);
            string info = null, title = m.label;
            Color col = ink;
            switch (kind)
            {
                case K_BOSS: col = st == 1 ? new Color(160, 160, 160, 255) : new Color(255, 120, 100, 255); break;
                case K_NPC: col = new Color(140, 225, 240, 255); break;
                case K_DOOR: info = st == 2 ? T(S_doorOpen) : st == 1 ? T(S_doorOpenable) : T(S_doorClosed); break;
                case K_CLUE: if (title == null) title = T(S_fClue); info = m.clueState == 0 ? T(S_clueAvail) : m.clueState == 1 ? T(S_clueLater) : T(S_clueUsed); col = CLUE_COLS[0]; break;
                case K_ZIP: title = T(S_zip); break;
                case K_GRAPPLE: title = T(S_grapple); col = new Color(140, 230, 160, 255); break;
                case K_CHEST: if (title == null) title = T(S_fChest); break;
                case K_SACK: if (title == null) title = T(S_fSack); break;
                case K_OBELISK: col = new Color(240, 200, 110, 255); break;
                case K_TOME: if (title == null) title = T(S_tome); col = new Color(255, 150, 225, 255); info = "Runereader Diedela - Pardoner's Vale"; break;
            }
            Consider(x, y, Math.Max(14f, r * 2.2f), title, info, col);
        }

        // filled five-point star textures, made once per pixel size with smooth (4x4 sampled) edges
        static readonly System.Collections.Generic.Dictionary<int, Common.Texture2D> starTex = new System.Collections.Generic.Dictionary<int, Common.Texture2D>();

        static Common.Texture2D StarTexture(int n)
        {
            Common.Texture2D t;
            if (starTex.TryGetValue(n, out t)) return t;
            var pts = new float[20];
            float ro = n / 2f - 0.5f, ri = ro * 0.47f, c = n / 2f, cyo = n * 0.04f;
            for (int k = 0; k < 10; k++)
            {
                double a = -Math.PI / 2 + k * Math.PI / 5;
                float rad = k % 2 == 0 ? ro : ri;
                pts[k * 2] = c + (float)Math.Cos(a) * rad; pts[k * 2 + 1] = c + cyo + (float)Math.Sin(a) * rad;
            }
            var data = new XColor[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int hit = 0;
                    for (int sy = 0; sy < 4; sy++)
                        for (int sx = 0; sx < 4; sx++)
                            if (InPoly(pts, x + (sx + 0.5f) / 4f, y + (sy + 0.5f) / 4f)) hit++;
                    data[y * n + x] = new XColor(255, 255, 255, hit * 255 / 16);
                }
            var xt = new XG.Texture2D(Game1.Instance.GraphicsDevice, n, n, false, XG.SurfaceFormat.Color);
            xt.SetData(data);
            t = new CommonMonoGame.Texture2DImpl(xt);
            starTex[n] = t;
            return t;
        }

        static bool InPoly(float[] p, float x, float y)
        {
            bool inside = false;
            int m = p.Length / 2;
            for (int i = 0, j = m - 1; i < m; j = i++)
            {
                float xi = p[i * 2], yi = p[i * 2 + 1], xj = p[j * 2], yj = p[j * 2 + 1];
                if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) inside = !inside;
            }
            return inside;
        }

        static void StarSprite(SpriteBatch sb, int cx, int cy, int size, Color col)
        {
            Common.Texture2D t = StarTexture(size);
            sb.Draw(t, new Rectangle(cx - size / 2, cy - size / 2, size, size), col);
        }

        // one map symbol; also used by the legend. state: door 0 locked / 1 can open / 2 open,
        // clue 0 usable / 1 not now / 2 used, boss 0 alive / 1 beaten. fade < 1 dims it (filter off).
        static void DrawSymbol(SpriteBatch sb, Common.Texture2D white, int kind, int x, int y, int r, int state, float fade)
        {
            var dark = new Color(15, 12, 10, 255) * fade;
            if (kind == K_OBELISK)
            {
                Box(sb, white, x, y, r, r * 2, dark, new Color(235, 185, 70, 255) * fade);
            }
            else if (kind == K_DOOR)
            {
                Color col = state == 2 ? new Color(70, 215, 95, 255) : state == 1 ? new Color(245, 165, 40, 255) : new Color(230, 55, 45, 255);
                Box(sb, white, x, y, Math.Max(3, r * 2 / 3), r * 2, dark, col * fade);
            }
            else if (kind == K_CHEST)
            {
                // a small chest: wide box, lid line, latch (mimics look the same, as in the game)
                int cw = (int)(r * 1.6f), ch = Math.Max(4, (int)(r * 1.1f));
                Box(sb, white, x, y, cw, ch, dark, CHEST_COL * fade);
                sb.Draw(white, new Rectangle(x - cw / 2, y - ch / 2 + ch / 3, cw, Math.Max(1, ch / 6)), new Color(90, 55, 25, 255) * fade);
                sb.Draw(white, new Rectangle(x - 1, y - 1, Math.Max(2, r / 4), Math.Max(2, r / 4)), new Color(255, 230, 120, 255) * fade);
            }
            else if (kind == K_CLUE)
            {
                // a framed "?" in the clue's state colour
                Color col = CLUE_COLS[Math.Max(0, Math.Min(2, state))] * fade;
                int cs = (int)(r * 2f);
                Box(sb, white, x, y, cs, cs, dark, col);
                sb.Draw(white, new Rectangle(x - cs / 2 + 1, y - cs / 2 + 1, cs - 2, cs - 2), new Color(20, 16, 24, 255) * fade);
                // "?" drawn as pixels: the game font is unreadable at this size
                int px = Math.Max(1, (cs - 2) / 7);
                int gx = x - px * 5 / 2, gy = y - px * 7 / 2;
                for (int row = 0; row < 7; row++)
                    for (int c = 0; c < 5; c++)
                        if (QMARK[row][c] == '#') sb.Draw(white, new Rectangle(gx + c * px, gy + row * px, px, px), col);
            }
            else if (kind == K_SACK)
            {
                int ss = Math.Max(3, (int)(r * 0.7f));
                Box(sb, white, x, y, ss, ss, dark, SACK_COL * fade);
            }
            else if (kind == K_ZIP)
            {
                Box(sb, white, x, y, r, r, dark, ZIP_COL * fade);
            }
            else if (kind == K_NPC)
            {
                Box(sb, white, x, y, r, r, dark, new Color(90, 215, 235, 255) * fade);
            }
            else if (kind == K_GRAPPLE)
            {
                // grapple point: a green ring
                int gs = Math.Max(6, (int)(r * 1.3f));
                Box(sb, white, x, y, gs, gs, dark, new Color(110, 220, 130, 255) * fade);
                int hole = Math.Max(2, gs / 3);
                sb.Draw(white, new Rectangle(x - hole / 2, y - hole / 2, hole, hole), new Color(18, 40, 24, 255) * fade);
            }
            else if (kind == K_TOME)
            {
                // Tome of Fates: a filled pink star with a dark rim and a light core, like the mage diamond
                int size = Math.Max(10, (int)(r * 3.4f));
                StarSprite(sb, x, y, size + 6, new Color(30, 8, 24, 255) * fade);
                StarSprite(sb, x, y, size, new Color(255, 95, 210, 255) * fade);
                Diamond(sb, white, x, y + size / 20, Math.Max(2, size / 9), new Color(255, 228, 246, 255) * fade);
            }
            else if (kind == K_MAGE_SYMBOL)
            {
                int b = (int)(r * 1.4f);
                Diamond(sb, white, x, y, b + 3, new Color(15, 8, 20, 255) * fade);
                Diamond(sb, white, x, y, b, MAGE_COL * fade);
                Diamond(sb, white, x, y, Math.Max(2, b / 3), new Color(255, 240, 255, 255) * fade);
            }
            else // boss: diamond, red while alive, grey once beaten
            {
                int b = (int)(r * 1.5f);
                Color col = state == 1 ? new Color(120, 120, 120, 230) : new Color(235, 50, 40, 255);
                Diamond(sb, white, x, y, b + 3, dark);
                Diamond(sb, white, x, y, b, col * fade);
                if (state == 0) Diamond(sb, white, x, y, Math.Max(2, b / 3), new Color(255, 220, 200, 255) * fade);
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
                    PaintCell(x, y); PaintCell(x - 1, y); PaintCell(x + 1, y); PaintCell(x, y - 1); PaintCell(x, y + 1);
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
                    PaintCell(x, y);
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
                        list.Add(new Marker { x = ch.loc.X / Map.H_CELL, y = ch.loc.Y / Map.V_CELL, kind = K_NPC, label = MageName(ch) });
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
                           || ((m.kind == K_CHEST || m.kind == K_SACK || m.kind == K_TOME) && m.done);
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
            texW = mapW * SW; texH = mapH * SH;
            pixels = new XColor[texW * texH];
            zoneKey = Path.GetFileNameWithoutExtension(path ?? "zone");
            foreach (char ch in Path.GetInvalidFileNameChars()) zoneKey = zoneKey.Replace(ch, '_');
            LoadSeen();
            if (xnaTex != null) { try { xnaTex.Dispose(); } catch { } }
            xnaTex = new XG.Texture2D(gd, texW, texH, false, XG.SurfaceFormat.Color);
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
                        string flag = null, boss = null, drop = null;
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
                            else if (k == "drop") drop = v;
                        }
                        if (t == "checkpoint" || t == "checkmain" || t == "arenacheck") m.kind = K_OBELISK;
                        else if (boss != null) { m.kind = K_BOSS; m.doneFlag = boss; }
                        else if (IsDoor(t) && flag != null) { m.kind = K_DOOR; m.doneFlag = flag; }
                        else if ((t == "zipline" || t == "zipend") && m.zip != null) m.kind = K_ZIP;
                        else if ((t == "chest" || t == "lockbox" || t == "mimic") && flag != null) { m.kind = K_CHEST; m.doneFlag = flag; m.mimic = t == "mimic"; }
                        else if (t == "sack" && flag != null && drop != null && drop.StartsWith("tome_")) { m.kind = K_TOME; m.doneFlag = flag; }
                        else if (t == "sack" && flag != null) { m.kind = K_SACK; m.doneFlag = flag; }
                        else if ((t == "mageclue" || t.StartsWith("sideclue")) && flag != null) { m.kind = K_CLUE; m.doneFlag = flag; m.clueMission = ClueMission(flag); }
                        if (m.kind >= 0) { m.label = m.kind == K_TOME ? LootTitle(drop) : TitleOf(m.mimic ? "chest" : t); list.Add(m); }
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
            // grapple points are single collision cells: give them a real marker, the texture dot is tiny
            try
            {
                var gl = new System.Collections.Generic.List<Marker>(markers);
                for (int y = 0; y < mapH; y++)
                    for (int x = 0; x < mapW; x++)
                        if (builtCol(x, y) == 20 && !(x > 0 && builtCol(x - 1, y) == 20) && !(y > 0 && builtCol(x, y - 1) == 20))
                            gl.Add(new Marker { x = x + 0.5f, y = y + 0.5f, kind = K_GRAPPLE, segIdx = -1 });
                markers = gl.ToArray();
            }
            catch (Exception e) { Log("grapple: " + e.Message); }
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
                    PaintCell(x, y);
                }
        }

        static int builtCol(int x, int y) { return ((Map.Col[,])builtFor)[x, y].col; }

        // ---- map look: carved stone in the game's dusk palette -----------------------------------
        static bool Solid(int v) { return v == 1 || v == 2 || v == 3 || (v >= 16 && v <= 19); }

        static bool SolidAt(int x, int y)
        {
            if (x < 0 || y < 0 || x >= mapW || y >= mapH) return true;
            return Solid(builtCol(x, y));
        }

        static int Noise(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663);
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                return (int)(h & 31) - 16;
            }
        }

        static XColor Shade(int r, int g, int b, int n, int a = 255)
        {
            return new XColor(Math.Max(0, Math.Min(255, r + n)), Math.Max(0, Math.Min(255, g + n)), Math.Max(0, Math.Min(255, b + n)), a);
        }

        static readonly XColor CLEAR = new XColor(0, 0, 0, 0);

        // paint the SW x SH block of one cell (only once explored, or with N)
        static void PaintCell(int cx, int cy)
        {
            if (cx < 0 || cy < 0 || cx >= mapW || cy >= mapH || pixels == null) return;
            bool vis = revealAll || seen[cx, cy];
            int v = vis ? builtCol(cx, cy) : -1;
            bool solid = vis && Solid(v);
            bool openUp = solid && !SolidAt(cx, cy - 1), openDown = solid && !SolidAt(cx, cy + 1);
            bool openLeft = solid && !SolidAt(cx - 1, cy), openRight = solid && !SolidAt(cx + 1, cy);
            bool shadow = vis && !solid && cy > 0 && SolidAt(cx, cy - 1);   // dark line under a ceiling
            for (int j = 0; j < SH; j++)
                for (int i = 0; i < SW; i++)
                {
                    int px = cx * SW + i, py = cy * SH + j;
                    XColor c;
                    if (!vis) c = CLEAR;
                    else if (solid)
                    {
                        int n = Noise(px, py) / 2;
                        if (openUp && j == 0) c = Shade(205, 186, 152, n / 2);                   // lit top edge
                        else if ((openLeft && i == 0) || (openRight && i == SW - 1) || (openDown && j == SH - 1))
                            c = Shade(150, 132, 112, n);                                           // carved side
                        else if (openUp && j == 1) c = Shade(140, 124, 104, n);                  // under the lip
                        else c = Shade(96, 84, 76, n + ((px / 3 + py / 2) % 5 == 0 ? -10 : 0)); // stone body
                    }
                    else c = Feature(v, i, j, px, py, shadow && j == 0);
                    pixels[py * texW + px] = c;
                }
            int x0 = cx * SW, y0 = cy * SH;
            if (x0 < dirtyX0) dirtyX0 = x0;
            if (y0 < dirtyY0) dirtyY0 = y0;
            if (x0 + SW - 1 > dirtyX1) dirtyX1 = x0 + SW - 1;
            if (y0 + SH - 1 > dirtyY1) dirtyY1 = y0 + SH - 1;
            texDirty = true;
        }

        // open cells and what sits in them: platforms, ladders, hazards, traversal points
        static XColor Feature(int v, int i, int j, int px, int py, bool shadow)
        {
            int n = Noise(px, py) / 4;
            XColor AIR = shadow ? Shade(18, 14, 26, n, 215) : Shade(32, 27, 44, n, 165);
            switch (v)
            {
                case 0: return AIR;
                case 4:                                                                 // spikes: teeth on the floor
                    return (j == SH - 1 || (j == SH - 2 && i % 2 == 0)) ? new XColor(200, 60, 50, 255) : AIR;
                case 15: return new XColor(95, 150, 60, 210);                         // poison
                case 5: case 6: case 7: case 8: case 9: case 12: case 13: case 14:     // wooden ledges
                    return j == 0 ? new XColor(176, 132, 82, 255) : j == 1 && (i == 0 || i == SW - 1) ? new XColor(110, 80, 50, 220) : AIR;
                case 10: case 11:                                                       // ladders: rails and rungs
                    return (i == 0 || i == SW - 1) ? new XColor(196, 148, 80, 255) : j == 1 ? new XColor(160, 118, 64, 255) : AIR;
                case 20: case 21: case 22: case 23: if (!show[F_TRAVEL]) return AIR; break;
            }
            switch (v)
            {
                case 20: return (j == 1 && (i == 1 || i == 2)) ? new XColor(120, 225, 140, 255) : AIR;   // grapple point
                case 21: case 22: return (j == 1 && (i == 1 || i == 2)) ? new XColor(250, 235, 150, 255) : AIR; // Luna
                case 23: return (i == 1 || i == 2) ? new XColor(95, 225, 225, 255) : AIR;                // ether vent
                case 89: return new XColor(95, 225, 225, 70);
                default: return v >= 90 ? new XColor(150, 105, 220, 120) : new XColor(130, 120, 115, 200);
            }
        }

        // send only the changed part of the map texture to the graphics card
        static void UploadDirty()
        {
            if (dirtyX1 < 0) return;
            int x0 = Math.Max(0, dirtyX0), y0 = Math.Max(0, dirtyY0);
            int x1 = Math.Min(texW - 1, dirtyX1), y1 = Math.Min(texH - 1, dirtyY1);
            dirtyX0 = dirtyY0 = int.MaxValue; dirtyX1 = dirtyY1 = -1;
            if (x1 < x0 || y1 < y0) return;
            int w = x1 - x0 + 1, h = y1 - y0 + 1;
            if (w == texW && h == texH) { xnaTex.SetData(pixels); return; }
            var part = new XColor[w * h];
            for (int y = 0; y < h; y++) Array.Copy(pixels, (y0 + y) * texW + x0, part, y * w, w);
            xnaTex.SetData(0, new Microsoft.Xna.Framework.Rectangle(x0, y0, w, h), part, 0, part.Length);
        }

        // gold double frame with small corner diamonds, like the game's menus
        static void Frame(SpriteBatch sb, Common.Texture2D white, Rectangle r, float ui, int alpha)
        {
            var gold = new Color(196, 170, 120, alpha);
            var dim = new Color(120, 100, 70, alpha);
            int t = Math.Max(1, (int)(2 * ui)), g = Math.Max(2, (int)(5 * ui));
            sb.Draw(white, new Rectangle(r.X - g - t, r.Y - g - t, r.Width + 2 * (g + t), t), gold);
            sb.Draw(white, new Rectangle(r.X - g - t, r.Y + r.Height + g, r.Width + 2 * (g + t), t), gold);
            sb.Draw(white, new Rectangle(r.X - g - t, r.Y - g, t, r.Height + 2 * g), gold);
            sb.Draw(white, new Rectangle(r.X + r.Width + g, r.Y - g, t, r.Height + 2 * g), gold);
            sb.Draw(white, new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, 1), dim);
            sb.Draw(white, new Rectangle(r.X - 1, r.Y + r.Height, r.Width + 2, 1), dim);
            sb.Draw(white, new Rectangle(r.X - 1, r.Y, 1, r.Height), dim);
            sb.Draw(white, new Rectangle(r.X + r.Width, r.Y, 1, r.Height), dim);
            int d = Math.Max(3, (int)(6 * ui));
            Diamond(sb, white, r.X - g - t / 2, r.Y - g - t / 2, d, gold);
            Diamond(sb, white, r.X + r.Width + g + t / 2, r.Y - g - t / 2, d, gold);
            Diamond(sb, white, r.X - g - t / 2, r.Y + r.Height + g + t / 2, d, gold);
            Diamond(sb, white, r.X + r.Width + g + t / 2, r.Y + r.Height + g + t / 2, d, gold);
        }
    }
}
