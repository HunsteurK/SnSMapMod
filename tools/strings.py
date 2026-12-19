# Map overlay texts per game language (index = Game1.language)
KEYS = ["title", "keyM", "keyN", "fogAll", "fogExplored", "mages", "chests", "sacks",
        "doorClosed", "doorOpenable", "doorOpen", "grapple", "luna", "ether", "zip", "keysHint", "miniHint",
        "fObelisk", "fBoss", "fNpc", "fDoor", "fMage", "fHiddenMage", "fChest", "fSack",
        "fMageTracked", "fMageAll", "fClue", "clueAvail", "clueLater", "clueUsed"]

L = {}
L[0] = ["Map", "M   minimap / map / hide", "N   fog: ", "show all", "explored areas",
        "Mages visible: ", "Chests left: ", "Sacks: ",
        "closed door", "can open now", "open", "grapple point", "Luna point", "ether vent",
        "zipline (2 linked anchors)", "Keys 1-8 work while the map is open", "M: full map",
        "Obelisks", "Bosses", "NPCs", "Doors and levers", "Mages", "Mages hidden by the hunt",
        "Unopened chests", "Untaken sacks and pouches"]
L[1] = ["Carte", "M   mini-carte / carte / masquer", "N   brouillard : ", "tout afficher", "zones explorées",
        "Mages visibles : ", "Coffres restants : ", "Sacs : ",
        "porte fermée", "ouvrable maintenant", "ouverte", "point de grappin", "point Luna", "évent d'éther",
        "tyrolienne (2 ancrages reliés)", "Touches 1 à 8 actives quand la carte est ouverte", "M : carte complète",
        "Obélisques", "Boss", "PNJ", "Portes et leviers", "Mages", "Mages cachés par la mission",
        "Coffres pas encore ouverts", "Sacs et bourses pas encore pris"]
L[2] = ["Mappa", "M   minimappa / mappa / nascondi", "N   nebbia: ", "mostra tutto", "zone esplorate",
        "Maghi visibili: ", "Forzieri rimasti: ", "Sacchi: ",
        "porta chiusa", "apribile ora", "aperta", "punto di aggancio", "punto Luna", "sfiato d'etere",
        "teleferica (2 ancoraggi collegati)", "Tasti 1-8 attivi con la mappa aperta", "M: mappa completa",
        "Obelischi", "Boss", "PNG", "Porte e leve", "Maghi", "Maghi nascosti dalla caccia",
        "Forzieri non ancora aperti", "Sacchi e borse non ancora presi"]
L[3] = ["Karte", "M   Minikarte / Karte / ausblenden", "N   Nebel: ", "alles zeigen", "erkundete Bereiche",
        "Sichtbare Magier: ", "Truhen übrig: ", "Säcke: ",
        "Tür geschlossen", "jetzt zu öffnen", "offen", "Greifpunkt", "Luna-Punkt", "Ätherschlot",
        "Seilbahn (2 verbundene Anker)", "Tasten 1-8 aktiv, wenn die Karte offen ist", "M: ganze Karte",
        "Obelisken", "Bosse", "NPCs", "Türen und Hebel", "Magier", "Von der Jagd versteckte Magier",
        "Ungeöffnete Truhen", "Nicht genommene Säcke und Beutel"]
L[4] = ["Mapa", "M   minimapa / mapa / ocultar", "N   niebla: ", "mostrar todo", "zonas exploradas",
        "Magos visibles: ", "Cofres restantes: ", "Sacos: ",
        "puerta cerrada", "se puede abrir", "abierta", "punto de garfio", "punto Luna", "respiradero de éter",
        "tirolina (2 anclajes unidos)", "Teclas 1-8 activas con el mapa abierto", "M: mapa completo",
        "Obeliscos", "Jefes", "PNJ", "Puertas y palancas", "Magos", "Magos ocultos por la cacería",
        "Cofres sin abrir", "Sacos y bolsas sin recoger"]
L[5] = ["Mapa", "M   minimapa / mapa / ocultar", "N   névoa: ", "mostrar tudo", "áreas exploradas",
        "Magos visíveis: ", "Baús restantes: ", "Sacos: ",
        "porta fechada", "pode abrir agora", "aberta", "ponto de gancho", "ponto Luna", "respiro de éter",
        "tirolesa (2 âncoras ligadas)", "Teclas 1-8 ativas com o mapa aberto", "M: mapa completo",
        "Obeliscos", "Chefes", "NPCs", "Portas e alavancas", "Magos", "Magos ocultos pela caçada",
        "Baús não abertos", "Sacos e bolsas não pegos"]
L[6] = ["マップ", "M   ミニマップ / マップ / 非表示", "N   霧: ", "すべて表示", "探索済み",
        "見えるメイジ: ", "残りの宝箱: ", "袋: ",
        "閉じた扉", "今開けられる", "開いた", "グラップルポイント", "ルナポイント", "エーテルの噴出口",
        "ジップライン (2つのアンカー)", "マップ表示中は1-8キーが使える", "M: 全体マップ",
        "オベリスク", "ボス", "NPC", "扉とレバー", "メイジ", "狩りで隠れたメイジ",
        "未開封の宝箱", "未取得の袋"]
L[7] = ["地图", "M   小地图 / 地图 / 隐藏", "N   迷雾: ", "全部显示", "已探索区域",
        "可见法师: ", "剩余宝箱: ", "袋子: ",
        "门已关闭", "现在可以打开", "已打开", "钩索点", "露娜点", "以太喷口",
        "滑索 (2个相连的锚点)", "打开地图时可用1-8键", "M: 完整地图",
        "方尖碑", "首领", "NPC", "门和拉杆", "法师", "被狩猎隐藏的法师",
        "未打开的宝箱", "未拿取的袋子"]
L[8] = ["지도", "M   작은 지도 / 지도 / 숨기기", "N   안개: ", "모두 표시", "탐험한 지역",
        "보이는 마법사: ", "남은 상자: ", "자루: ",
        "닫힌 문", "지금 열 수 있음", "열림", "갈고리 지점", "루나 지점", "에테르 분출구",
        "짚라인 (연결된 고정점 2개)", "지도가 열려 있을 때 1-8 키 사용", "M: 전체 지도",
        "오벨리스크", "보스", "NPC", "문과 레버", "마법사", "사냥에 숨겨진 마법사",
        "열지 않은 상자", "줍지 않은 자루"]
L[9] = ["Карта", "M   мини-карта / карта / скрыть", "N   туман: ", "показать всё", "исследованные зоны",
        "Видимые маги: ", "Сундуков осталось: ", "Мешков: ",
        "дверь закрыта", "можно открыть", "открыта", "точка крюка", "точка Луны", "эфирная отдушина",
        "канатная дорога (2 связанных якоря)", "Клавиши 1-8 работают при открытой карте", "M: полная карта",
        "Обелиски", "Боссы", "NPC", "Двери и рычаги", "Маги", "Маги, скрытые охотой",
        "Неоткрытые сундуки", "Невзятые мешки и кошели"]
L[10] = ["Mapa", "M   minimapa / mapa / ukryj", "N   mgła: ", "pokaż wszystko", "zbadane obszary",
         "Widoczni magowie: ", "Pozostałe skrzynie: ", "Worki: ",
         "drzwi zamknięte", "można otworzyć", "otwarte", "punkt haka", "punkt Luny", "otwór eteru",
         "tyrolka (2 połączone kotwice)", "Klawisze 1-8 działają przy otwartej mapie", "M: pełna mapa",
         "Obeliski", "Bossowie", "NPC", "Drzwi i dźwignie", "Magowie", "Magowie ukryci przez polowanie",
         "Nieotwarte skrzynie", "Niezabrane worki i sakiewki"]
L[11] = ["地圖", "M   小地圖 / 地圖 / 隱藏", "N   迷霧: ", "全部顯示", "已探索區域",
         "可見法師: ", "剩餘寶箱: ", "袋子: ",
         "門已關閉", "現在可以打開", "已打開", "鉤索點", "露娜點", "以太噴口",
         "滑索 (2個相連的錨點)", "打開地圖時可用1-8鍵", "M: 完整地圖",
         "方尖碑", "首領", "NPC", "門和拉桿", "法師", "被狩獵隱藏的法師",
         "未打開的寶箱", "未拿取的袋子"]

# added: tracked-mage filter and mage clues
for _i, _v in {0: ["Mages (tracked only)", "Mages (all)", "Mage clues", "clue available", "clue not available now", "clue already used"], "1": ["Mages (traqué seulement)", "Mages (tous)", "Indices de mages", "indice disponible", "indice indisponible pour l'instant", "indice déjà utilisé"], "2": ["Maghi (solo quello braccato)", "Maghi (tutti)", "Indizi dei maghi", "indizio disponibile", "indizio non disponibile ora", "indizio già usato"], "3": ["Magier (nur verfolgter)", "Magier (alle)", "Magier-Hinweise", "Hinweis verfügbar", "Hinweis gerade nicht verfügbar", "Hinweis schon benutzt"], "4": ["Magos (solo el rastreado)", "Magos (todos)", "Pistas de magos", "pista disponible", "pista no disponible ahora", "pista ya usada"], "5": ["Magos (só o rastreado)", "Magos (todos)", "Pistas de magos", "pista disponível", "pista indisponível agora", "pista já usada"], "6": ["メイジ (追跡中のみ)", "メイジ (すべて)", "メイジの手がかり", "手がかり あり", "手がかり 今は不可", "手がかり 使用済み"], "7": ["法师 (仅追踪中)", "法师 (全部)", "法师线索", "线索可用", "线索暂不可用", "线索已使用"], "8": ["마법사 (추적 중만)", "마법사 (전체)", "마법사 단서", "단서 사용 가능", "단서 지금 사용 불가", "단서 이미 사용함"], "9": ["Маги (только отслеживаемый)", "Маги (все)", "Улики магов", "улика доступна", "улика сейчас недоступна", "улика уже использована"], "10": ["Magowie (tylko tropiony)", "Magowie (wszyscy)", "Wskazówki magów", "wskazówka dostępna", "wskazówka teraz niedostępna", "wskazówka już użyta"], "11": ["法師 (僅追蹤中)", "法師 (全部)", "法師線索", "線索可用", "線索暫不可用", "線索已使用"]}.items():
    L[int(_i)] = L[int(_i)] + _v
