using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace DescentForge;

public static class Textos
{
	private static readonly Dictionary<string, string> CHECO;

	private static string _idioma;

	private static bool _sePuedePreguntar;

	private static float _proximaPregunta;

	private static readonly Dictionary<string, Dictionary<string, string>> TABLA_GALERIA;

	private static readonly Dictionary<string, string> CHECO_GALERIA;

	private static readonly Dictionary<string, Dictionary<string, string>> TABLA;

	public static int Cambio { get; private set; }

	public static string Idioma
	{
		get
		{
			if (!_sePuedePreguntar)
			{
				return _idioma ?? "en";
			}
			if (_idioma != null && Time.unscaledTime < _proximaPregunta)
			{
				return _idioma;
			}
			_proximaPregunta = Time.unscaledTime + 0.5f;
			string text = Preguntar();
			if (!string.IsNullOrEmpty(text) && text != _idioma)
			{
				Bootstrap.Log((_idioma == null) ? ("idioma del juego: " + text) : ("el jugador ha cambiado el idioma: " + _idioma + " → " + text));
				_idioma = text;
				Cambio++;
			}
			return _idioma ?? "en";
		}
	}

	public static string T(string clave, params object[] args)
	{
		if (!TABLA.TryGetValue(clave, out var value))
		{
			return clave;
		}
		string idioma = Idioma;
		if (!value.TryGetValue(idioma, out var value2))
		{
			int num = idioma.IndexOf('-');
			if (num <= 0 || !value.TryGetValue(idioma.Substring(0, num), out value2))
			{
				value2 = value["en"];
			}
		}
		if (args == null || args.Length == 0)
		{
			return value2;
		}
		return string.Format(value2, args);
	}

	public static void Permitir()
	{
		_sePuedePreguntar = true;
	}

	private static string Preguntar()
	{
		try
		{
			return ((Type.GetType("I2.Loc.LocalizationManager, Assembly-CSharp")?.GetProperty("CurrentLanguageCode", BindingFlags.Static | BindingFlags.Public))?.GetValue(null) as string)?.ToLowerInvariant();
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no he podido leer el idioma del juego: " + ex.Message);
			_sePuedePreguntar = false;
			return "en";
		}
	}

	private static Dictionary<string, string> D(string en, string es, string fr, string de, string pl, string pt, string zhcn, string zhtw, string it, string ko, string ru, string hu)
	{
		return new Dictionary<string, string>
		{
			{ "en", en },
			{ "es", es },
			{ "fr", fr },
			{ "de", de },
			{ "pl", pl },
			{ "pt", pt },
			{ "zh-cn", zhcn },
			{ "zh-tw", zhtw },
			{ "it", it },
			{ "ko", ko },
			{ "ru", ru },
			{ "hu", hu }
		};
	}

	static Textos()
	{
		CHECO = new Dictionary<string, string>
		{
			["boton"] = "MAPY KOMUNITY",
			["titulo"] = "Mapy komunity",
			["nada_de_eso"] = "Nic z toho",
			["otra_cosa"] = "Něco jiného…",
			["fin_encuentro"] = "Konec střetnutí.",
			["marca_derrota"] = "PORÁŽKA",
			["marca_objetivo"] = "CÍL",
			["en_la_mesa"] = "Na stole:",
			["sin_tablero"] = "Plán mapy se nepodařilo sestavit, takže se nic dalšího neumístilo. Ukonči a spusť mapu znovu.",
			["marca_opcional"] = "VOLITELNÉ",
			["opcional_cumplido"] = "Volitelný cíl splněn: {0}",
			["confirmar_derrota"] = "Pokud se to stalo, mise je právě teď prohraná. Určitě?",
			["confirmar_objetivo"] = "Pokud se to stalo, mise je právě teď vyhraná. Určitě?",
			["si_seguro"] = "Ano, stalo se",
			["no_volver"] = "Ne, zpět",
			["pon_esta"] = "Postavte sem {0}.",
			["pon_objeto"] = "Položte předmět na zvýrazněná políčka:",
			["pon_objetos"] = "Položte předměty na zvýrazněná políčka:",
			["y_tambien"] = "A také:",
			["piso"] = "patro {0}",
			["pon_heroes"] = "Hrdinové začínají na zvýrazněných políčkách.",
			["pon_heroes_loseta"] = "Hrdinové začínají na dílku {0}, na zvýrazněných políčkách.",
			["pon_heroes_losetas"] = "Hrdinové začínají na dílcích {0}, na zvýrazněných políčkách.",
			["derrota_hero_seen"] = "Hrdinové byli odhaleni",
			["derrota_ritual_completed"] = "Nepřátelský rituál byl dokončen",
			["derrota_item_lost"] = "Klíčový předmět byl ztracen",
			["derrota_alarm_raised"] = "Spustil se poplach",
			["derrota_enemy_reaches_area"] = "Nepřítel dosáhl oblasti",
			["derrota_object_destroyed"] = "Chráněný předmět byl zničen",
			["derrota_npc_defeated"] = "Doprovázený spojenec padl",
			["accion_showEnemyActivation"] = "Přečtěte aktivační kartu toho nepřítele",
			["accion_playCutscene"] = "Přehrajte scénu v aplikaci",
			["accion_outlineObject"] = "Všimněte si toho předmětu",
			["accion_setEnemyTarget"] = "Ten nepřítel mění cíl",
			["accion_reduceThreat"] = "Snižte hrozbu",
			["accion_removeItem"] = "Odhoďte ten předmět",
			["accion_giveRecipe"] = "Zapište si ten recept do knihy družiny",
			["accion_removeMaterials"] = "Odevzdejte ty výrobní materiály",
			["accion_blockRandomSpawn"] = "Ten nepřítel se už neobjevuje v náhodných příchodech",
			["accion_unblockRandomSpawn"] = "Ten nepřítel se zase může objevit v náhodných příchodech",
			["accion_setHeroOnFire"] = "Hrdina začne hořet",
			["accion_moveHero"] = "Přesuňte toho hrdinu",
			["accion_moveHeroes"] = "Přesuňte hrdiny do oblasti",
			["accion_healHeroes"] = "Hrdinové se léčí",
			["accion_damageRandomHero"] = "Náhodný hrdina utrpí zranění",
			["accion_startFire"] = "V oblasti vypukne požár: položte žetony ohně",
			["accion_removeGold"] = "Družina ztrácí zlato",
			["accion_removeRandomMaterial"] = "Družina ztrácí náhodné materiály",
			["accion_damageHero"] = "Hrdina utrpí zranění",
			["ev_enemy_area"] = "Nepřítel vstoupil do oblasti",
			["ev_enemy_activated"] = "aktivoval se nepřítel",
			["ya_puesta"] = "už na desce",
			["ojear"] = "{0} — vyber hrdinu a použij ho na to.",
			["botin_titulo"] = "Kořist",
			["grupo_elige"] = "SKUPINA VOLÍ...",
			["prueba_exitos"] = "Zkouška vyžaduje {0} úspěch(y).",
			["sin_mapas"] = "Zatím tu nejsou žádné mapy.\n\nZkopíruj soubory .dmap do:",
			["jugar"] = "Hrát",
			["actualizar"] = "Obnovit seznam",
			["carpeta"] = "Otevřít složku",
			["cerrar"] = "Zavřít",
			["anadir"] = "Přidat scénář",
			["elige_archivo"] = "Vyber soubor .dmap nebo .dcamp, který chceš přidat",
			["subir"] = "O složku výš",
			["sin_nada_aqui"] = "V této složce není co přidat.",
			["anadido"] = "«{0}» přidáno. Už je v seznamu.",
			["no_anadido"] = "Nepodařilo se přidat: {0}",
			["no_arranca"] = "Nepodařilo se spustit: {0}",
			["fallo"] = "Spuštění selhalo: {0}",
			["no_carpeta"] = "Nepodařilo se otevřít složku: {0}",
			["overlay"] = "DescentForge {0} běží · {1} · F8 skryje",
			["mapas_n"] = "Map ve složce CustomMaps: {0}",
			["no_lee_carpeta"] = "složku CustomMaps nelze přečíst: {0}",
			["autor"] = "od {0}",
			["losetas"] = "dílků: {0}",
			["enemigos"] = "nepřátel: {0}",
			["heroes"] = "{0}–{1} hrdinů",
			["nodos"] = "cílů: {0}",
			["exige_acto2"] = "vyžaduje 2. dějství",
			["campanas"] = "Kampaně",
			["mapas_sueltos"] = "Jednotlivé mapy",
			["sin_campana_base"] = "nemáš žádnou kampaň hry, na které by se dala postavit tato.",
			["campana_sin_inicio"] = "na začátku této kampaně se neobjeví žádný cíl.",
			["campana_lista"] = "«{0}» je připravena. Její cíle se objeví na mapě světa — vydej se tam.",
			["campana_abierta"] = "Otevřená kampaň: {0}",
			["retira_losetas"] = "Odeberte z plánu: {0}. Vracejí se do krabice.",
			["oro_perdido"] = "Družina ztratila {0} zlata.",
			["oro_no_habia"] = "Družina neměla žádné zlato, o které by přišla.",
			["materiales_perdidos"] = "Družina ztratila: {0}.",
			["materiales_no_habia"] = "Družina neměla žádné materiály, o které by přišla.",
			["accion_extra"] = "Hrdina může provést jednu akci navíc.",
			["escolta_nombre"] = "chráněnec",
			["si"] = "Ano",
			["no"] = "Ne",
			["sin_miniatura"] = "Všechny tvé figurky {0} už jsou na plánu: tato nevstoupí.",
			["ojear_punto"] = "{0}: bod zájmu. Pro průzkum vyber hrdinu (klepni na portrét) a klepni sem. Nestojí akci; hrdina musí stát vedle nebo na něm.",
			["coloca_losetas"] = "Položte na stůl {0} nových dílků",
			["salidas"] = "Hrdinové začínají na:",
			["ha_pasado"] = "Stalo se to?",
			["nada_que_declarar"] = "Teď není co ohlásit.",
			["ev_hero_area"] = "Hrdina vstoupil do oblasti",
			["ev_hero_cell"] = "Hrdina vstoupil na políčko",
			["ev_all_heroes_area"] = "Všichni hrdinové jsou v oblasti",
			["ev_hero_leaves"] = "Hrdina opustil oblast",
			["ev_hero_specific"] = "Tento hrdina vstoupil do oblasti",
			["ev_hero_defeated"] = "Hrdina byl poražen",
			["ev_hero_health"] = "Hrdina je těžce raněn",
			["ev_party_health"] = "Družina je těžce raněna",
			["ev_hero_fire"] = "Hrdina hoří",
			["ev_interacted"] = "Předmět byl použit",
			["ev_door"] = "Dveře byly otevřeny",
			["ev_chest"] = "Truhla byla otevřena",
			["ev_item"] = "Předmět byl získán",
			["accion_damageHeroes"] = "Každý hrdina utrpí zranění",
			["accion_openDoor"] = "Otevřete dveře na desce",
			["accion_closeDoor"] = "Zavřete dveře na desce",
			["accion_lockDoor"] = "Zamkněte dveře na desce",
			["accion_unlockDoor"] = "Odemkněte dveře na desce",
			["puerta_cerrada"] = "Dveře nejdou otevřít.",
			["mision_por_revelar"] = "Prozkoumejte: mise teprve bude odhalena.",
			["puerta_abierta"] = "Odstraňte žeton dveří.",
			["accion_giveLoot"] = "Lízněte si kartu kořisti",
			["minutos"] = "~{0} min",
			["sin_escena_base"] = "není žádný úkol hry, který bych mohl použít jako základní scénu.",
			["coloca_objetos"] = "Rozmísti tyto žetony (sloupec, řada):",
			["objetivo_cumplido"] = "Cíl splněn: {0}",
			["objetivo_generico"] = "cíl mapy",
			["usar_objeto"] = "Použito na stole:",
			["obj_chest"] = "Truhla",
			["obj_shelf"] = "Police",
			["obj_lectern"] = "Pultík",
			["obj_well"] = "Studna",
			["obj_cauldron"] = "Kotel",
			["obj_door"] = "Dveře",
			["obj_sighttoken"] = "Zajímavé místo",
			["obj_bell"] = "Zvon",
			["obj_bloodshrine"] = "Krvavá svatyně",
			["obj_fire"] = "Oheň",
			["obj_ladder"] = "Žebřík",
			["obj_statue"] = "Socha",
			["obj_wagon"] = "Vůz",
			["obj_vault"] = "Trezor",
			["obj_platform"] = "Plošina",
			["coloca"] = "Rozmísti tyto figurky (sloupec, řada):",
			["faltan_heroes"] = "jsou potřeba 2 hrdinové a našel jsem jen {0}."
		};
		TABLA_GALERIA = new Dictionary<string, Dictionary<string, string>>
		{
			["act_buscar"] = D("Check for update", "Buscar actualización", "Chercher une mise à jour", "Nach Update suchen", "Sprawdź aktualizację", "Procurar atualização", "检查更新", "檢查更新", "Cerca aggiornamenti", "업데이트 확인", "Проверить обновление", "Frissítés keresése"),
			["act_mirando"] = D("Checking…", "Mirando…", "Vérification…", "Wird geprüft…", "Sprawdzanie…", "Verificando…", "正在检查…", "正在檢查…", "Controllo…", "확인 중…", "Проверка…", "Ellenőrzés…"),
			["act_al_dia"] = D("You have the latest ({0}).", "Tienes la última ({0}).", "Vous avez la dernière ({0}).", "Du hast die neueste ({0}).", "Masz najnowszą ({0}).", "Você tem a mais recente ({0}).", "已是最新版（{0}）。", "已是最新版（{0}）。", "Hai l'ultima ({0}).", "최신 버전입니다 ({0}).", "У вас последняя ({0}).", "A legújabb van fent ({0})."),
			["act_error"] = D("Could not check: {0}", "No se ha podido mirar: {0}", "Vérification impossible : {0}", "Prüfung fehlgeschlagen: {0}", "Nie udało się sprawdzić: {0}", "Não foi possível verificar: {0}", "无法检查：{0}", "無法檢查：{0}", "Impossibile controllare: {0}", "확인할 수 없습니다: {0}", "Не удалось проверить: {0}", "Nem sikerült ellenőrizni: {0}"),
			["act_error_instalar"] = D("Could not install it (nothing was changed): {0}", "No se ha podido instalar (no se ha tocado nada): {0}", "Installation impossible (rien n'a été modifié) : {0}", "Installation fehlgeschlagen (nichts wurde geändert): {0}", "Nie udało się zainstalować (nic nie zmieniono): {0}", "Não foi possível instalar (nada foi alterado): {0}", "无法安装（未做任何更改）：{0}", "無法安裝（未做任何變更）：{0}", "Impossibile installare (nulla è stato modificato): {0}", "설치할 수 없습니다 (아무것도 바뀌지 않음): {0}", "Не удалось установить (ничего не изменено): {0}", "Nem sikerült telepíteni (semmi sem változott): {0}"),
			["act_no_cambia"] = D("the mod file could not be replaced (is the game folder read-only?)", "no se ha podido cambiar el archivo del mod (¿la carpeta del juego es de solo lectura?)", "impossible de remplacer le fichier du mod (dossier du jeu en lecture seule ?)", "die Mod-Datei konnte nicht ersetzt werden (Spielordner schreibgeschützt?)", "nie udało się podmienić pliku moda (folder gry tylko do odczytu?)", "não foi possível trocar o arquivo do mod (a pasta do jogo é somente leitura?)", "无法替换模组文件（游戏文件夹是否只读？）", "無法替換模組檔案（遊戲資料夾是否唯讀？）", "impossibile sostituire il file del mod (cartella del gioco in sola lettura?)", "모드 파일을 바꿀 수 없습니다 (게임 폴더가 읽기 전용인가요?)", "не удалось заменить файл мода (папка игры только для чтения?)", "a mod fájlját nem sikerült lecserélni (írásvédett a játék mappája?)"),
			["act_pendiente"] = D("(It will be put in place the next time you open the game with the launcher.)", "(Se pondrá la próxima vez que abras el juego con el lanzador.)", "(Elle sera mise en place la prochaine fois que vous ouvrirez le jeu avec le lanceur.)", "(Sie wird beim nächsten Start des Spiels über den Launcher eingesetzt.)", "(Zostanie zainstalowana przy następnym uruchomieniu gry przez launcher.)", "(Será colocada na próxima vez que você abrir o jogo pelo iniciador.)", "（下次通过启动器打开游戏时生效。）", "（下次透過啟動器開啟遊戲時生效。）", "(Verrà messa al suo posto la prossima volta che apri il gioco con il launcher.)", "(다음에 런처로 게임을 열 때 적용됩니다.)", "(Она будет установлена при следующем запуске игры через лаунчер.)", "(A következő indításkor az indító teszi a helyére.)"),
			["act_hay"] = D("Version {0} is out (you have {1}).", "Hay una versión nueva: {0} (tienes la {1}).", "Nouvelle version : {0} (vous avez la {1}).", "Neue Version: {0} (du hast {1}).", "Nowa wersja: {0} (masz {1}).", "Versão nova: {0} (você tem a {1}).", "新版本：{0}（当前 {1}）。", "新版本：{0}（目前 {1}）。", "Nuova versione: {0} (hai la {1}).", "새 버전: {0} (현재 {1}).", "Новая версия: {0} (у вас {1}).", "Új verzió: {0} (neked {1} van)."),
			["act_notas"] = D("What's new", "Qué trae", "Nouveautés", "Neuerungen", "Co nowego", "Novidades", "更新内容", "更新內容", "Novità", "변경 사항", "Что нового", "Újdonságok"),
			["act_instalar"] = D("Install {0}", "Instalar la {0}", "Installer la {0}", "{0} installieren", "Zainstaluj {0}", "Instalar a {0}", "安装 {0}", "安裝 {0}", "Installa la {0}", "{0} 설치", "Установить {0}", "{0} telepítése"),
			["act_instalando"] = D("Installing {0}…", "Instalando la {0}…", "Installation de la {0}…", "{0} wird installiert…", "Instalowanie {0}…", "Instalando a {0}…", "正在安装 {0}…", "正在安裝 {0}…", "Installazione della {0}…", "{0} 설치 중…", "Установка {0}…", "{0} telepítése…"),
			["act_hecho"] = D("Version {0} installed. Restart the game to use it.", "Instalada la {0}. Reinicia el juego para usarla.", "Version {0} installée. Redémarrez le jeu pour l'utiliser.", "Version {0} installiert. Starte das Spiel neu, um sie zu nutzen.", "Zainstalowano {0}. Uruchom grę ponownie, aby jej używać.", "Versão {0} instalada. Reinicie o jogo para usá-la.", "已安装 {0}。重启游戏后生效。", "已安裝 {0}。重新啟動遊戲後生效。", "Installata la {0}. Riavvia il gioco per usarla.", "{0} 설치 완료. 게임을 다시 시작하세요.", "Версия {0} установлена. Перезапустите игру.", "A(z) {0} telepítve. Indítsd újra a játékot."),
			["act_salir"] = D("Quit the game", "Salir del juego", "Quitter le jeu", "Spiel beenden", "Wyjdź z gry", "Sair do jogo", "退出游戏", "結束遊戲", "Esci dal gioco", "게임 종료", "Выйти из игры", "Kilépés"),
			["act_sin_lanzador"] = D("(The launcher could not be updated: download the new package once and use its launcher from then on.)", "(El lanzador no se ha podido actualizar: baja el paquete nuevo una vez y usa su lanzador a partir de ahora.)", "(Le lanceur n'a pas pu être mis à jour : téléchargez une fois le nouveau paquet et utilisez son lanceur.)", "(Der Launcher konnte nicht aktualisiert werden: Lade einmal das neue Paket und nutze ab dann dessen Launcher.)", "(Nie udało się zaktualizować launchera: pobierz raz nowy pakiet i używaj odtąd jego launchera.)", "(Não foi possível atualizar o iniciador: baixe o pacote novo uma vez e use o iniciador dele a partir de agora.)", "（启动器无法更新：请下载一次新安装包，并从此使用其中的启动器。）", "（啟動器無法更新：請下載一次新安裝包，並從此使用其中的啟動器。）", "(Impossibile aggiornare il launcher: scarica una volta il nuovo pacchetto e usa da allora il suo launcher.)", "(런처를 업데이트할 수 없습니다: 새 패키지를 한 번 받아 그 런처를 사용하세요.)", "(Не удалось обновить лаунчер: скачайте новый пакет один раз и пользуйтесь его лаунчером.)", "(Az indítót nem sikerült frissíteni: töltsd le egyszer az új csomagot, és onnantól azt az indítót használd.)"),
			["act_lanzador_fallo"] = D("(The launcher could not be replaced: {0})", "(No se ha podido cambiar el lanzador: {0})", "(Impossible de remplacer le lanceur : {0})", "(Der Launcher konnte nicht ersetzt werden: {0})", "(Nie udało się podmienić launchera: {0})", "(Não foi possível trocar o iniciador: {0})", "（无法替换启动器：{0}）", "（無法替換啟動器：{0}）", "(Impossibile sostituire il launcher: {0})", "(런처를 교체할 수 없습니다: {0})", "(Не удалось заменить лаунчер: {0})", "(Az indítót nem sikerült lecserélni: {0})"),
			["gal_pestana"] = D("Gallery", "Galería", "Galerie", "Galerie", "Galeria", "Galeria", "画廊", "畫廊", "Galleria", "갤러리", "Галерея", "Galéria"),
			["gal_intro"] = D("Scenarios and campaigns published by the community on the website. The mod only connects when you press «Search the gallery», and it sends nothing: it only reads.", "Escenarios y campañas que publica la comunidad en la web. El mod solo se conecta cuando pulsas «Buscar en la galería», y no envía nada: solo lee.", "Scénarios et campagnes publiés par la communauté sur le site. Le mod ne se connecte que lorsque vous appuyez sur « Chercher dans la galerie », et n'envoie rien : il ne fait que lire.", "Szenarien und Kampagnen, die die Community auf der Website veröffentlicht. Der Mod verbindet sich nur, wenn du auf „In der Galerie suchen“ drückst, und sendet nichts: Er liest nur.", "Scenariusze i kampanie publikowane przez społeczność na stronie. Mod łączy się tylko po naciśnięciu „Szukaj w galerii” i niczego nie wysyła: tylko czyta.", "Cenários e campanhas publicados pela comunidade no site. O mod só se conecta quando você aperta «Buscar na galeria», e não envia nada: apenas lê.", "社区在网站上发布的场景和战役。只有按下“搜索画廊”时模组才会联网，且不发送任何内容：只读取。", "社群在網站上發布的場景和戰役。只有按下「搜尋畫廊」時模組才會連線，且不傳送任何內容：只讀取。", "Scenari e campagne pubblicati dalla comunità sul sito. Il mod si collega solo quando premi «Cerca nella galleria» e non invia nulla: legge soltanto.", "커뮤니티가 웹사이트에 올린 시나리오와 캠페인입니다. 「갤러리 검색」을 누를 때만 연결하며, 아무것도 보내지 않고 읽기만 합니다.", "Сценарии и кампании, которые сообщество публикует на сайте. Мод подключается только когда вы нажимаете «Искать в галерее» и ничего не отправляет: только читает.", "A közösség által a weboldalon közzétett forgatókönyvek és hadjáratok. A mod csak akkor csatlakozik, ha megnyomod a „Keresés a galériában” gombot, és semmit sem küld: csak olvas."),
			["gal_buscar_btn"] = D("Search the gallery", "Buscar en la galería", "Chercher dans la galerie", "In der Galerie suchen", "Szukaj w galerii", "Buscar na galeria", "搜索画廊", "搜尋畫廊", "Cerca nella galleria", "갤러리 검색", "Искать в галерее", "Keresés a galériában"),
			["gal_cargando"] = D("Loading the gallery…", "Cargando la galería…", "Chargement de la galerie…", "Galerie wird geladen…", "Wczytywanie galerii…", "Carregando a galeria…", "正在加载画廊…", "正在載入畫廊…", "Caricamento della galleria…", "갤러리를 불러오는 중…", "Загрузка галереи…", "Galéria betöltése…"),
			["gal_error"] = D("The gallery could not be loaded: {0}", "No se ha podido cargar la galería: {0}", "Impossible de charger la galerie : {0}", "Die Galerie konnte nicht geladen werden: {0}", "Nie udało się wczytać galerii: {0}", "Não foi possível carregar a galeria: {0}", "无法加载画廊：{0}", "無法載入畫廊：{0}", "Impossibile caricare la galleria: {0}", "갤러리를 불러올 수 없습니다: {0}", "Не удалось загрузить галерею: {0}", "A galéria nem tölthető be: {0}"),
			["gal_recargar"] = D("Search again", "Buscar de nuevo", "Chercher à nouveau", "Erneut suchen", "Szukaj ponownie", "Buscar de novo", "重新搜索", "重新搜尋", "Cerca di nuovo", "다시 검색", "Искать снова", "Újrakeresés"),
			["gal_reintentar"] = D("Try again", "Reintentar", "Réessayer", "Erneut versuchen", "Spróbuj ponownie", "Tentar de novo", "重试", "重試", "Riprova", "다시 시도", "Повторить", "Újra"),
			["gal_vacia"] = D("Nothing has been published yet.", "Aún no hay nada publicado.", "Rien n'a encore été publié.", "Noch nichts veröffentlicht.", "Nic jeszcze nie opublikowano.", "Ainda não há nada publicado.", "还没有发布任何内容。", "還沒有發布任何內容。", "Non c'è ancora niente di pubblicato.", "아직 올라온 것이 없습니다.", "Пока ничего не опубликовано.", "Még semmi sincs közzétéve."),
			["gal_nada"] = D("Nothing matches those filters.", "Nada casa con esos filtros.", "Rien ne correspond à ces filtres.", "Nichts passt zu diesen Filtern.", "Nic nie pasuje do tych filtrów.", "Nada corresponde a esses filtros.", "没有符合这些筛选条件的内容。", "沒有符合這些篩選條件的內容。", "Niente corrisponde a questi filtri.", "조건에 맞는 항목이 없습니다.", "Ничего не подходит под эти фильтры.", "Semmi sem felel meg a szűrőknek."),
			["gal_buscar"] = D("Search:", "Buscar:", "Chercher :", "Suchen:", "Szukaj:", "Buscar:", "搜索：", "搜尋：", "Cerca:", "검색:", "Поиск:", "Keresés:"),
			["gal_todos_idiomas"] = D("Any language", "Cualquier idioma", "Toute langue", "Jede Sprache", "Dowolny język", "Qualquer idioma", "任意语言", "任意語言", "Qualsiasi lingua", "모든 언어", "Любой язык", "Bármely nyelv"),
			["gal_todos_tipos"] = D("Scenarios and campaigns", "Escenarios y campañas", "Scénarios et campagnes", "Szenarien und Kampagnen", "Scenariusze i kampanie", "Cenários e campanhas", "场景和战役", "場景和戰役", "Scenari e campagne", "시나리오와 캠페인", "Сценарии и кампании", "Forgatókönyvek és hadjáratok"),
			["gal_escenario"] = D("Scenario", "Escenario", "Scénario", "Szenario", "Scenariusz", "Cenário", "场景", "場景", "Scenario", "시나리오", "Сценарий", "Forgatókönyv"),
			["gal_campana"] = D("Campaign", "Campaña", "Campagne", "Kampagne", "Kampania", "Campanha", "战役", "戰役", "Campagna", "캠페인", "Кампания", "Hadjárat"),
			["gal_n_escenarios"] = D("{0} scenarios", "{0} escenarios", "{0} scénarios", "{0} Szenarien", "{0} scenariuszy", "{0} cenários", "{0} 个场景", "{0} 個場景", "{0} scenari", "시나리오 {0}개", "сценариев: {0}", "{0} forgatókönyv"),
			["gal_cualquier_grupo"] = D("Any party", "Cualquier grupo", "Tout groupe", "Jede Gruppe", "Dowolna drużyna", "Qualquer grupo", "任意队伍", "任意隊伍", "Qualsiasi gruppo", "모든 파티", "Любая группа", "Bármely csapat"),
			["gal_para_n"] = D("For {0} heroes", "Para {0} héroes", "Pour {0} héros", "Für {0} Helden", "Dla {0} bohaterów", "Para {0} heróis", "{0} 名英雄", "{0} 名英雄", "Per {0} eroi", "영웅 {0}명", "Для {0} героев", "{0} hősnek"),
			["gal_cualquier_caja"] = D("Any box", "Cualquier caja", "Toute boîte", "Jede Box", "Dowolne pudełko", "Qualquer caixa", "任意盒装", "任意盒裝", "Qualsiasi scatola", "모든 상자", "Любая коробка", "Bármely doboz"),
			["gal_solo_base"] = D("Core box only", "Solo caja base", "Boîte de base uniquement", "Nur Grundspiel", "Tylko podstawka", "Só caixa base", "仅基础盒", "僅基礎盒", "Solo scatola base", "기본 상자만", "Только базовая коробка", "Csak alapdoboz"),
			["gal_acto2"] = D("Needs Act II", "Necesita Acto II", "Nécessite l'Acte II", "Benötigt Akt II", "Wymaga Aktu II", "Precisa do Ato II", "需要第二幕", "需要第二幕", "Richiede l'Atto II", "2막 필요", "Нужен Акт II", "II. felvonás kell"),
			["gal_cualquier_estilo"] = D("Any style", "Cualquier estilo", "Tout style", "Jeder Stil", "Dowolny styl", "Qualquer estilo", "任意风格", "任意風格", "Qualsiasi stile", "모든 스타일", "Любой стиль", "Bármely stílus"),
			["gal_recientes"] = D("Newest", "Más recientes", "Plus récents", "Neueste", "Najnowsze", "Mais recentes", "最新", "最新", "Più recenti", "최신순", "Сначала новые", "Legújabb"),
			["gal_por_titulo"] = D("By title", "Por título", "Par titre", "Nach Titel", "Według tytułu", "Por título", "按标题", "按標題", "Per titolo", "제목순", "По названию", "Cím szerint"),
			["gal_de"] = D("by {0}", "de {0}", "par {0}", "von {0}", "autor: {0}", "de {0}", "作者：{0}", "作者：{0}", "di {0}", "{0} 제작", "автор: {0}", "{0} műve"),
			["gal_heroes"] = D("{0} heroes", "{0} héroes", "{0} héros", "{0} Helden", "{0} bohaterów", "{0} heróis", "{0} 名英雄", "{0} 名英雄", "{0} eroi", "영웅 {0}명", "героев: {0}", "{0} hős"),
			["gal_min"] = D("{0} min", "{0} min", "{0} min", "{0} Min.", "{0} min", "{0} min", "{0} 分钟", "{0} 分鐘", "{0} min", "{0}분", "{0} мин", "{0} perc"),
			["gal_caja_base"] = D("Core box", "Caja base", "Boîte de base", "Grundspiel", "Podstawka", "Caixa base", "基础盒", "基礎盒", "Scatola base", "기본 상자", "Базовая коробка", "Alapdoboz"),
			["gal_caja_acto2"] = D("Act II", "Acto II", "Acte II", "Akt II", "Akt II", "Ato II", "第二幕", "第二幕", "Atto II", "2막", "Акт II", "II. felvonás"),
			["gal_bajar"] = D("Download", "Bajar", "Télécharger", "Herunterladen", "Pobierz", "Baixar", "下载", "下載", "Scarica", "받기", "Скачать", "Letöltés"),
			["gal_actualizar"] = D("Update", "Actualizar", "Mettre à jour", "Aktualisieren", "Aktualizuj", "Atualizar", "更新", "更新", "Aggiorna", "업데이트", "Обновить", "Frissítés"),
			["gal_tengo"] = D("✓ Downloaded", "✓ Bajado", "✓ Téléchargé", "✓ Heruntergeladen", "✓ Pobrano", "✓ Baixado", "✓ 已下载", "✓ 已下載", "✓ Scaricato", "✓ 받음", "✓ Скачано", "✓ Letöltve"),
			["gal_bajando"] = D("Downloading…", "Bajando…", "Téléchargement…", "Wird geladen…", "Pobieranie…", "Baixando…", "下载中…", "下載中…", "Download…", "받는 중…", "Скачивание…", "Letöltés…"),
			["gal_ver_ficha"] = D("Details", "Ver ficha", "Détails", "Details", "Szczegóły", "Ver ficha", "详情", "詳情", "Dettagli", "자세히", "Подробнее", "Részletek"),
			["gal_cerrar_ficha"] = D("Close details", "Cerrar ficha", "Fermer", "Details schließen", "Zamknij szczegóły", "Fechar ficha", "收起", "收起", "Chiudi dettagli", "닫기", "Скрыть", "Részletek bezárása"),
			["gal_sin_acto2"] = D("You need Act II to play it.", "Necesitas el Acto II para jugarlo.", "Il vous faut l'Acte II pour y jouer.", "Du brauchst Akt II, um es zu spielen.", "Potrzebujesz Aktu II, aby w to zagrać.", "Você precisa do Ato II para jogar.", "需要第二幕才能游玩。", "需要第二幕才能遊玩。", "Ti serve l'Atto II per giocarci.", "플레이하려면 2막이 필요합니다.", "Чтобы играть, нужен Акт II.", "A játékhoz a II. felvonás kell."),
			["gal_mod_viejo"] = D("It needs DescentForge {0} or newer.", "Pide DescentForge {0} o más nuevo.", "Nécessite DescentForge {0} ou plus récent.", "Benötigt DescentForge {0} oder neuer.", "Wymaga DescentForge {0} lub nowszego.", "Precisa do DescentForge {0} ou mais novo.", "需要 DescentForge {0} 或更新版本。", "需要 DescentForge {0} 或更新版本。", "Richiede DescentForge {0} o più recente.", "DescentForge {0} 이상이 필요합니다.", "Нужен DescentForge {0} или новее.", "DescentForge {0} vagy újabb kell."),
			["gal_bajado"] = D("«{0}» downloaded: it is in «{1}».", "«{0}» bajado: está en «{1}».", "« {0} » téléchargé : il se trouve dans « {1} ».", "„{0}“ heruntergeladen: Es ist unter „{1}“.", "Pobrano „{0}”: jest w zakładce „{1}”.", "«{0}» baixado: está em «{1}».", "已下载「{0}」：位于「{1}」。", "已下載「{0}」：位於「{1}」。", "«{0}» scaricato: è in «{1}».", "「{0}」을(를) 받았습니다: 「{1}」에 있습니다.", "«{0}» скачан: он в разделе «{1}».", "„{0}” letöltve: a(z) „{1}” fülön van."),
			["gal_no_bajado"] = D("«{0}» could not be downloaded: {1}", "No se ha podido bajar «{0}»: {1}", "Impossible de télécharger « {0} » : {1}", "„{0}“ konnte nicht heruntergeladen werden: {1}", "Nie udało się pobrać „{0}”: {1}", "Não foi possível baixar «{0}»: {1}", "无法下载「{0}」：{1}", "無法下載「{0}」：{1}", "Impossibile scaricare «{0}»: {1}", "「{0}」을(를) 받을 수 없습니다: {1}", "Не удалось скачать «{0}»: {1}", "„{0}” nem tölthető le: {1}"),
			["gal_subir"] = D("Upload a map", "Subir un mapa", "Publier une carte", "Karte hochladen", "Wyślij mapę", "Enviar um mapa", "上传地图", "上傳地圖", "Carica una mappa", "지도 올리기", "Загрузить карту", "Térkép feltöltése"),
			["gal_web"] = D("Open on the web", "Abrir en la web", "Ouvrir sur le site", "Im Web öffnen", "Otwórz w sieci", "Abrir no site", "在网页中打开", "在網頁中開啟", "Apri sul sito", "웹에서 열기", "Открыть на сайте", "Megnyitás a weben"),
			["gal_dificultad"] = D("Difficulty", "Dificultad", "Difficulté", "Schwierigkeit", "Poziom trudności", "Dificuldade", "难度", "難度", "Difficoltà", "난이도", "Сложность", "Nehézség"),
			["gal_losetas"] = D("Tiles", "Losetas", "Tuiles", "Kacheln", "Kafelki", "Peças", "板块", "板塊", "Tessere", "타일", "Тайлы", "Lapkák"),
			["gal_pisos"] = D("{0} levels", "{0} pisos", "{0} niveaux", "{0} Ebenen", "{0} poziomy", "{0} andares", "{0} 层", "{0} 層", "{0} piani", "{0}층", "этажей: {0}", "{0} szint"),
			["gal_salas"] = D("Rooms", "Salas", "Salles", "Räume", "Pomieszczenia", "Salas", "房间", "房間", "Stanze", "방", "Комнаты", "Termek"),
			["gal_mesa"] = D("Table", "Mesa", "Table", "Tisch", "Stół", "Mesa", "桌面", "桌面", "Tavolo", "테이블", "Стол", "Asztal"),
			["gal_casillas"] = D("{0} × {1} squares", "{0} × {1} casillas", "{0} × {1} cases", "{0} × {1} Felder", "{0} × {1} pól", "{0} × {1} casas", "{0} × {1} 格", "{0} × {1} 格", "{0} × {1} caselle", "{0} × {1}칸", "{0} × {1} клеток", "{0} × {1} mező"),
			["gal_enemigos"] = D("Enemies", "Enemigos", "Ennemis", "Gegner", "Wrogowie", "Inimigos", "敌人", "敵人", "Nemici", "적", "Враги", "Ellenfelek"),
			["gal_objetos"] = D("Objects", "Objetos", "Objets", "Objekte", "Obiekty", "Objetos", "物件", "物件", "Oggetti", "오브젝트", "Объекты", "Tárgyak"),
			["gal_objetivos"] = D("Objectives", "Objetivos", "Objectifs", "Ziele", "Cele", "Objetivos", "目标", "目標", "Obiettivi", "목표", "Цели", "Célok"),
			["gal_opcionales"] = D("{0} optional", "{0} opcionales", "{0} facultatifs", "{0} optional", "{0} opcjonalne", "{0} opcionais", "{0} 个可选", "{0} 個可選", "{0} facoltativi", "선택 {0}개", "необязательных: {0}", "{0} választható"),
			["gal_disparadores"] = D("Triggers", "Disparadores", "Déclencheurs", "Auslöser", "Wyzwalacze", "Gatilhos", "触发器", "觸發器", "Trigger", "트리거", "Триггеры", "Kioldók"),
			["gal_musica"] = D("Custom music", "Música propia", "Musique personnalisée", "Eigene Musik", "Własna muzyka", "Música própria", "自定义音乐", "自訂音樂", "Musica propria", "사용자 음악", "Своя музыка", "Saját zene"),
			["gal_propios"] = D("Custom monsters", "Monstruos propios", "Monstres personnalisés", "Eigene Monster", "Własne potwory", "Monstros próprios", "自定义怪物", "自訂怪物", "Mostri propri", "사용자 괴물", "Свои монстры", "Saját szörnyek"),
			["gal_mod"] = D("Mod needed", "Mod necesario", "Mod requis", "Benötigter Mod", "Wymagany mod", "Mod necessário", "所需模组", "所需模組", "Mod richiesto", "필요한 모드", "Нужный мод", "Szükséges mod"),
			["gal_probado"] = D("Playtested", "Probado en mesa", "Testé en partie", "Am Tisch getestet", "Przetestowane", "Testado na mesa", "已试玩", "已試玩", "Provato al tavolo", "테스트 플레이", "Проверено за столом", "Kipróbálva"),
			["gal_probado_no"] = D("Not playtested", "Sin probar", "Non testé", "Nicht getestet", "Nieprzetestowane", "Sem testar", "未试玩", "未試玩", "Non provato", "테스트 안 됨", "Не проверено", "Nincs kipróbálva"),
			["gal_probado_con"] = D("Yes, with {0} heroes", "Sí, con {0} héroes", "Oui, avec {0} héros", "Ja, mit {0} Helden", "Tak, z {0} bohaterami", "Sim, com {0} heróis", "是，{0} 名英雄", "是，{0} 名英雄", "Sì, con {0} eroi", "예, 영웅 {0}명", "Да, с {0} героями", "Igen, {0} hőssel"),
			["gal_version"] = D("Version", "Versión", "Version", "Version", "Wersja", "Versão", "版本", "版本", "Versione", "버전", "Версия", "Verzió"),
			["gal_publicado"] = D("Published", "Publicado", "Publié", "Veröffentlicht", "Opublikowano", "Publicado", "发布", "發布", "Pubblicato", "게시", "Опубликовано", "Közzétéve"),
			["gal_actualizado"] = D("Updated", "Actualizado", "Mis à jour", "Aktualisiert", "Zaktualizowano", "Atualizado", "更新", "更新", "Aggiornato", "업데이트", "Обновлено", "Frissítve"),
			["gal_por"] = D("Uploaded by", "Subido por", "Publié par", "Hochgeladen von", "Wysłane przez", "Enviado por", "上传者", "上傳者", "Caricato da", "올린 사람", "Загрузил", "Feltöltötte"),
			["gal_notas"] = D("Set-up notes", "Notas para montarlo", "Notes de mise en place", "Aufbauhinweise", "Uwagi do przygotowania", "Notas para montar", "布置说明", "布置說明", "Note per la preparazione", "준비 메모", "Заметки по подготовке", "Előkészítési jegyzetek"),
			["gal_destinos"] = D("Destinations", "Destinos", "Destinations", "Ziele", "Miejsca", "Destinos", "目的地", "目的地", "Destinazioni", "목적지", "Пункты", "Úti célok"),
			["gal_dialogos"] = D("Dialogues", "Diálogos", "Dialogues", "Dialoge", "Dialogi", "Diálogos", "对话", "對話", "Dialoghi", "대화", "Диалоги", "Párbeszédek"),
			["gal_inventario"] = D("Starting inventory", "Inventario de salida", "Inventaire de départ", "Startinventar", "Ekwipunek startowy", "Inventário inicial", "初始物品", "初始物品", "Inventario iniziale", "시작 인벤토리", "Стартовый инвентарь", "Kezdő felszerelés"),
			["gal_si"] = D("Yes", "Sí", "Oui", "Ja", "Tak", "Sim", "是", "是", "Sì", "예", "Да", "Igen"),
			["gal_facil"] = D("Easy", "Fácil", "Facile", "Leicht", "Łatwy", "Fácil", "简单", "簡單", "Facile", "쉬움", "Легко", "Könnyű"),
			["gal_normal"] = D("Normal", "Normal", "Normal", "Normal", "Normalny", "Normal", "普通", "普通", "Normale", "보통", "Нормально", "Normál"),
			["gal_dificil"] = D("Hard", "Difícil", "Difficile", "Schwer", "Trudny", "Difícil", "困难", "困難", "Difficile", "어려움", "Сложно", "Nehéz"),
			["gal_guerra"] = D("Warfare", "Guerra", "Guerre", "Krieg", "Wojna", "Guerra", "战争", "戰爭", "Guerra", "전쟁", "Война", "Háború"),
			["etq_combate"] = D("Combat", "Combate", "Combat", "Kampf", "Walka", "Combate", "战斗", "戰鬥", "Combattimento", "전투", "Бой", "Harc"),
			["etq_exploracion"] = D("Exploration", "Exploración", "Exploration", "Erkundung", "Eksploracja", "Exploração", "探索", "探索", "Esplorazione", "탐험", "Исследование", "Felfedezés"),
			["etq_puzle"] = D("Puzzle", "Puzle", "Énigme", "Rätsel", "Zagadka", "Quebra-cabeça", "解谜", "解謎", "Enigma", "퍼즐", "Головоломка", "Fejtörő"),
			["etq_narrativa"] = D("Story", "Narrativa", "Récit", "Geschichte", "Fabuła", "Narrativa", "剧情", "劇情", "Narrativa", "이야기", "Сюжет", "Történet"),
			["etq_defensa"] = D("Defence", "Defensa", "Défense", "Verteidigung", "Obrona", "Defesa", "防御", "防禦", "Difesa", "방어", "Оборона", "Védelem"),
			["etq_escolta"] = D("Escort", "Escolta", "Escorte", "Eskorte", "Eskorta", "Escolta", "护送", "護送", "Scorta", "호위", "Сопровождение", "Kíséret"),
			["etq_contrarreloj"] = D("Against the clock", "Contrarreloj", "Contre la montre", "Gegen die Zeit", "Wyścig z czasem", "Contra o relógio", "限时", "限時", "Contro il tempo", "시간 제한", "На время", "Időre"),
			["etq_jefe"] = D("Boss fight", "Jefe final", "Boss final", "Bosskampf", "Walka z bossem", "Chefe final", "首领战", "首領戰", "Boss finale", "보스전", "Финальный босс", "Főellenség"),
			["etq_sigilo"] = D("Stealth", "Sigilo", "Discrétion", "Schleichen", "Skradanie", "Furtividade", "潜行", "潛行", "Furtività", "잠입", "Скрытность", "Lopakodás"),
			["etq_mazmorra"] = D("Dungeon", "Mazmorra", "Donjon", "Verlies", "Loch", "Masmorra", "地下城", "地下城", "Sotterraneo", "던전", "Подземелье", "Kazamata"),
			["etq_aire-libre"] = D("Outdoors", "Aire libre", "Plein air", "Im Freien", "Na zewnątrz", "Ao ar livre", "户外", "戶外", "All'aperto", "야외", "На открытом воздухе", "Szabadtér"),
			["etq_humor"] = D("Humour", "Humor", "Humour", "Humor", "Humor", "Humor", "幽默", "幽默", "Umorismo", "유머", "Юмор", "Humor")
		};
		CHECO_GALERIA = new Dictionary<string, string>
		{
			["act_buscar"] = "Hledat aktualizaci",
			["act_mirando"] = "Kontroluji…",
			["act_al_dia"] = "Máte nejnovější ({0}).",
			["act_error"] = "Nepodařilo se zkontrolovat: {0}",
			["act_hay"] = "Nová verze: {0} (máte {1}).",
			["act_no_cambia"] = "soubor módu se nepodařilo nahradit (je složka hry jen pro čtení?)",
			["act_pendiente"] = "(Nasadí se při příštím spuštění hry přes spouštěč.)",
			["act_error_instalar"] = "Instalace se nezdařila (nic se nezměnilo): {0}",
			["act_notas"] = "Co je nového",
			["act_instalar"] = "Nainstalovat {0}",
			["act_instalando"] = "Instaluji {0}…",
			["act_hecho"] = "Verze {0} nainstalována. Restartujte hru.",
			["act_salir"] = "Ukončit hru",
			["act_sin_lanzador"] = "(Spouštěč se nepodařilo aktualizovat: jednou stáhněte nový balíček a od té doby používejte jeho spouštěč.)",
			["act_lanzador_fallo"] = "(Spouštěč se nepodařilo nahradit: {0})",
			["gal_pestana"] = "Galerie",
			["gal_intro"] = "Scénáře a kampaně, které komunita zveřejňuje na webu. Mód se připojí jen po stisknutí „Hledat v galerii“ a nic neodesílá: pouze čte.",
			["gal_buscar_btn"] = "Hledat v galerii",
			["gal_cargando"] = "Načítání galerie…",
			["gal_error"] = "Galerii se nepodařilo načíst: {0}",
			["gal_reintentar"] = "Zkusit znovu",
			["gal_recargar"] = "Hledat znovu",
			["gal_vacia"] = "Zatím nic nebylo zveřejněno.",
			["gal_nada"] = "Těmto filtrům nic neodpovídá.",
			["gal_buscar"] = "Hledat:",
			["gal_todos_idiomas"] = "Libovolný jazyk",
			["gal_todos_tipos"] = "Scénáře a kampaně",
			["gal_escenario"] = "Scénář",
			["gal_campana"] = "Kampaň",
			["gal_n_escenarios"] = "scénářů: {0}",
			["gal_cualquier_grupo"] = "Libovolná družina",
			["gal_para_n"] = "Pro {0} hrdiny",
			["gal_cualquier_caja"] = "Libovolná krabice",
			["gal_solo_base"] = "Jen základní krabice",
			["gal_acto2"] = "Vyžaduje II. dějství",
			["gal_cualquier_estilo"] = "Libovolný styl",
			["gal_recientes"] = "Nejnovější",
			["gal_por_titulo"] = "Podle názvu",
			["gal_de"] = "autor: {0}",
			["gal_heroes"] = "hrdinů: {0}",
			["gal_min"] = "{0} min",
			["gal_caja_base"] = "Základní krabice",
			["gal_caja_acto2"] = "II. dějství",
			["gal_bajar"] = "Stáhnout",
			["gal_actualizar"] = "Aktualizovat",
			["gal_tengo"] = "✓ Staženo",
			["gal_bajando"] = "Stahování…",
			["gal_ver_ficha"] = "Podrobnosti",
			["gal_cerrar_ficha"] = "Zavřít podrobnosti",
			["gal_sin_acto2"] = "Ke hraní potřebujete II. dějství.",
			["gal_mod_viejo"] = "Vyžaduje DescentForge {0} nebo novější.",
			["gal_bajado"] = "„{0}“ staženo: najdete ho v „{1}“.",
			["gal_no_bajado"] = "„{0}“ se nepodařilo stáhnout: {1}",
			["gal_subir"] = "Nahrát mapu",
			["gal_web"] = "Otevřít na webu",
			["gal_dificultad"] = "Obtížnost",
			["gal_losetas"] = "Dílce",
			["gal_pisos"] = "pater: {0}",
			["gal_salas"] = "Místnosti",
			["gal_mesa"] = "Stůl",
			["gal_casillas"] = "{0} × {1} polí",
			["gal_enemigos"] = "Nepřátelé",
			["gal_objetos"] = "Předměty",
			["gal_objetivos"] = "Cíle",
			["gal_opcionales"] = "nepovinných: {0}",
			["gal_disparadores"] = "Spouštěče",
			["gal_musica"] = "Vlastní hudba",
			["gal_propios"] = "Vlastní nestvůry",
			["gal_mod"] = "Potřebný mód",
			["gal_probado"] = "Vyzkoušeno u stolu",
			["gal_probado_no"] = "Nevyzkoušeno",
			["gal_probado_con"] = "Ano, s {0} hrdiny",
			["gal_version"] = "Verze",
			["gal_publicado"] = "Zveřejněno",
			["gal_actualizado"] = "Aktualizováno",
			["gal_por"] = "Nahrál",
			["gal_notas"] = "Poznámky k přípravě",
			["gal_destinos"] = "Cíle cest",
			["gal_dialogos"] = "Dialogy",
			["gal_inventario"] = "Počáteční vybavení",
			["gal_si"] = "Ano",
			["gal_facil"] = "Snadná",
			["gal_normal"] = "Normální",
			["gal_dificil"] = "Těžká",
			["gal_guerra"] = "Válka",
			["etq_combate"] = "Boj",
			["etq_exploracion"] = "Průzkum",
			["etq_puzle"] = "Hádanka",
			["etq_narrativa"] = "Příběh",
			["etq_defensa"] = "Obrana",
			["etq_escolta"] = "Doprovod",
			["etq_contrarreloj"] = "Proti času",
			["etq_jefe"] = "Souboj s bossem",
			["etq_sigilo"] = "Plížení",
			["etq_mazmorra"] = "Kobka",
			["etq_aire-libre"] = "Venku",
			["etq_humor"] = "Humor"
		};
		TABLA = new Dictionary<string, Dictionary<string, string>>
		{
			["boton"] = D("COMMUNITY MAPS", "MAPAS DE LA COMUNIDAD", "CARTES DE LA COMMUNAUTÉ", "COMMUNITY-KARTEN", "MAPY SPOŁECZNOŚCI", "MAPAS DA COMUNIDADE", "社区地图", "社群地圖", "MAPPE DELLA COMUNITÀ", "커뮤니티 맵", "КАРТЫ СООБЩЕСТВА", "KÖZÖSSÉGI PÁLYÁK"),
			["titulo"] = D("Community maps", "Mapas de la comunidad", "Cartes de la communauté", "Community-Karten", "Mapy społeczności", "Mapas da comunidade", "社区地图", "社群地圖", "Mappe della comunità", "커뮤니티 맵", "Карты сообщества", "Közösségi pályák"),
			["sin_mapas"] = D("No maps yet.\n\nDrop .dmap files into:", "Todavía no hay ningún mapa.\n\nCopia archivos .dmap en:", "Aucune carte pour l'instant.\n\nPlacez des fichiers .dmap dans :", "Noch keine Karten.\n\nLege .dmap-Dateien hier ab:", "Nie ma jeszcze żadnych map.\n\nSkopiuj pliki .dmap do:", "Ainda não há mapas.\n\nCopie arquivos .dmap para:", "还没有任何地图。\n\n请将 .dmap 文件放入：", "還沒有任何地圖。\n\n請將 .dmap 檔案放入：", "Ancora nessuna mappa.\n\nCopia i file .dmap in:", "아직 맵이 없습니다.\n\n.dmap 파일을 다음 폴더에 넣으세요:", "Карт пока нет.\n\nСкопируйте файлы .dmap в:", "Még nincs egyetlen pálya sem.\n\nMásolj .dmap fájlokat ide:"),
			["prueba_exitos"] = D("The test needs {0} success(es).", "La prueba pide {0} éxito(s).", "L’épreuve demande {0} succès.", "Die Probe verlangt {0} Erfolg(e).", "Test wymaga {0} sukces(ów).", "O teste pede {0} sucesso(s).", "此检定需要 {0} 个成功。", "此檢定需要 {0} 個成功。", "La prova richiede {0} successo/i.", "판정에 성공 {0}개가 필요하다.", "Проверка требует {0} успех(ов).", "A próba {0} sikert kér."),
			["grupo_elige"] = D("THE GROUP CHOOSES...", "EL GRUPO ELIGE...", "LE GROUPE CHOISIT...", "DIE GRUPPE ENTSCHEIDET...", "GRUPA WYBIERA...", "O GRUPO ESCOLHE...", "队伍做出选择……", "隊伍做出選擇……", "IL GRUPPO SCEGLIE...", "일행이 선택한다...", "ОТРЯД ВЫБИРАЕТ...", "A CSAPAT VÁLASZT..."),
			["botin_titulo"] = D("Treasure", "Botín", "Butin", "Beute", "Łup", "Espólio", "战利品", "戰利品", "Bottino", "전리품", "Добыча", "Zsákmány"),
			["ojear_punto"] = D("{0}: point of interest. To explore it, choose a hero (tap their portrait) and tap here. It costs no action; the hero must be next to it or on it.", "{0}: punto de interés. Para explorarlo, elige un héroe (toca su retrato) y toca aquí. No gasta acción; el héroe tiene que estar al lado o encima.", "{0} : point d'intérêt. Pour l'explorer, choisissez un héros (touchez son portrait) puis touchez ici. Cela ne coûte aucune action ; le héros doit être à côté ou dessus.", "{0}: Interessanter Ort. Zum Erkunden wählt einen Helden (Porträt antippen) und tippt hier. Kostet keine Aktion; der Held muss daneben oder darauf stehen.", "{0}: punkt zainteresowania. Aby go zbadać, wybierz bohatera (dotknij portretu) i dotknij tutaj. Nie kosztuje akcji; bohater musi stać obok lub na nim.", "{0}: ponto de interesse. Para explorá-lo, escolha um herói (toque no retrato) e toque aqui. Não gasta ação; o herói precisa estar ao lado ou em cima.", "{0}：兴趣点。选择一名英雄（点击其头像）后点击此处进行探索。不消耗行动；英雄需在其旁边或其上。", "{0}：興趣點。選擇一名英雄（點擊其頭像）後點擊此處進行探索。不消耗行動；英雄需在其旁邊或其上。", "{0}: punto di interesse. Per esplorarlo scegli un eroe (tocca il ritratto) e tocca qui. Non costa azioni; l'eroe deve essere accanto o sopra.", "{0}: 관심 지점. 탐색하려면 영웅을 선택(초상화 터치)하고 여기를 터치하세요. 행동을 쓰지 않으며, 영웅이 옆이나 위에 있어야 합니다.", "{0}: точка интереса. Чтобы исследовать её, выберите героя (коснитесь портрета) и коснитесь здесь. Действие не тратится; герой должен стоять рядом или на ней.", "{0}: érdekes pont. Felderítéshez válassz hőst (érintsd meg a portréját), majd érintsd meg ezt. Nem kerül akcióba; a hősnek mellette vagy rajta kell állnia."),
			["ojear"] = D("{0} — choose a hero and use them on it.", "{0} — elige un héroe y úsalo sobre esto.", "{0} — choisis un héros et utilise-le dessus.", "{0} — wähle einen Helden und setze ihn daran ein.", "{0} — wybierz bohatera i użyj go na tym.", "{0} — escolhe um herói e usa-o nisto.", "{0} — 选择一名英雄并对其使用。", "{0} — 選擇一名英雄並對其使用。", "{0} — scegli un eroe e usalo su questo.", "{0} — 영웅을 골라 여기에 사용하세요.", "{0} — выберите героя и используйте его на этом.", "{0} — válassz egy hőst, és használd rajta."),
			["ya_puesta"] = D("already on the board", "ya está en el tablero", "déjà sur le plateau", "schon auf dem Spielplan", "już na planszy", "já está no tabuleiro", "已在板面上", "已在板面上", "già sul tabellone", "이미 판 위에 있음", "уже на поле", "már a táblán van"),
			["pon_esta"] = D("Place {0} here.", "Poned aquí a {0}.", "Placez {0} ici.", "Stellt {0} hierher.", "Postawcie tu {0}.", "Coloquem {0} aqui.", "把 {0} 放在这里。", "把 {0} 放在這裡。", "Mettete qui {0}.", "여기에 {0}을(를) 놓으세요.", "Поставьте сюда {0}.", "Tegyétek ide: {0}."),
			["pon_objeto"] = D("Place the object on the highlighted spaces:", "Poned el objeto en las casillas resaltadas:", "Placez l'objet sur les cases en surbrillance :", "Stellt das Objekt auf die hervorgehobenen Felder:", "Postawcie obiekt na podświetlonych polach:", "Coloquem o objeto nas casas destacadas:", "把物件放在高亮的格子上：", "把物件放在高亮的格子上：", "Mettete l'oggetto sulle caselle evidenziate:", "강조된 칸에 물체를 놓으세요:", "Поставьте объект на подсвеченные клетки:", "Tegyétek a tárgyat a kiemelt mezőkre:"),
			["pon_objetos"] = D("Place the objects on the highlighted spaces:", "Poned los objetos en las casillas resaltadas:", "Placez les objets sur les cases en surbrillance :", "Stellt die Objekte auf die hervorgehobenen Felder:", "Postawcie obiekty na podświetlonych polach:", "Coloquem os objetos nas casas destacadas:", "把这些物件放在高亮的格子上：", "把這些物件放在高亮的格子上：", "Mettete gli oggetti sulle caselle evidenziate:", "강조된 칸에 물체들을 놓으세요:", "Поставьте объекты на подсвеченные клетки:", "Tegyétek a tárgyakat a kiemelt mezőkre:"),
			["y_tambien"] = D("And also:", "Y también:", "Et aussi :", "Und außerdem:", "A także:", "E também:", "还有：", "還有：", "E inoltre:", "그리고:", "А также:", "És még:"),
			["piso"] = D("level {0}", "piso {0}", "niveau {0}", "Ebene {0}", "poziom {0}", "nível {0}", "第 {0} 层", "第 {0} 層", "livello {0}", "{0}층", "уровень {0}", "{0}. szint"),
			["poner_terreno"] = D("Place this terrain piece: {0}.", "Coloca esta pieza de terreno: {0}.", "Posez cette pièce de terrain : {0}.", "Platziere dieses Geländeteil: {0}.", "Postaw ten element terenu: {0}.", "Coloque esta peça de terreno: {0}.", "放置这块地形板块：{0}。", "放置這塊地形板塊：{0}。", "Piazzate questo pezzo di terreno: {0}.", "이 지형 피스를 놓으세요: {0}.", "Разместите этот элемент ландшафта: {0}.", "Helyezze el ezt a tereprésztert: {0}."),
			["poned_losetas"] = D("Place these tiles: {0}.", "Poned estas losetas: {0}.", "Placez ces tuiles : {0}.", "Legt diese Plättchen aus: {0}.", "Połóżcie te kafelki: {0}.", "Coloquem estas peças: {0}.", "放置这些板块：{0}。", "放置這些板塊：{0}。", "Piazzate queste tessere: {0}.", "다음 타일을 놓으세요: {0}.", "Выложите эти тайлы: {0}.", "Tegyétek le ezeket a lapkákat: {0}."),
			["pon_heroes"] = D("The heroes start on the highlighted spaces.", "Los héroes empiezan en las casillas marcadas.", "Les héros commencent sur les cases en surbrillance.", "Die Helden beginnen auf den markierten Feldern.", "Bohaterowie zaczynają na podświetlonych polach.", "Os heróis começam nos espaços destacados.", "英雄从高亮的格子开始。", "英雄從高亮的格子開始。", "Gli eroi iniziano sulle caselle evidenziate.", "영웅은 강조된 칸에서 시작합니다.", "Герои начинают на подсвеченных клетках.", "A hősök a kiemelt mezőkön kezdenek."),
			["pon_heroes_loseta"] = D("The heroes start on tile {0}, on the highlighted spaces.", "Los héroes empiezan en la loseta {0}, en las casillas marcadas.", "Les héros commencent sur la tuile {0}, sur les cases en surbrillance.", "Die Helden beginnen auf Plättchen {0}, auf den markierten Feldern.", "Bohaterowie zaczynają na kafelku {0}, na podświetlonych polach.", "Os heróis começam no ladrilho {0}, nos espaços destacados.", "英雄从地图板 {0} 的高亮格子开始。", "英雄從地圖板 {0} 的高亮格子開始。", "Gli eroi iniziano sulla tessera {0}, sulle caselle evidenziate.", "영웅은 타일 {0}의 강조된 칸에서 시작합니다.", "Герои начинают на тайле {0}, на подсвеченных клетках.", "A hősök a(z) {0} csempén, a kiemelt mezőkön kezdenek."),
			["pon_heroes_losetas"] = D("The heroes start on tiles {0}, on the highlighted spaces.", "Los héroes empiezan en las losetas {0}, en las casillas marcadas.", "Les héros commencent sur les tuiles {0}, sur les cases en surbrillance.", "Die Helden beginnen auf den Plättchen {0}, auf den markierten Feldern.", "Bohaterowie zaczynają na kafelkach {0}, na podświetlonych polach.", "Os heróis começam nos ladrilhos {0}, nos espaços destacados.", "英雄从地图板 {0} 的高亮格子开始。", "英雄從地圖板 {0} 的高亮格子開始。", "Gli eroi iniziano sulle tessere {0}, sulle caselle evidenziate.", "영웅은 타일 {0}의 강조된 칸에서 시작합니다.", "Герои начинают на тайлах {0}, на подсвеченных клетках.", "A hősök a(z) {0} csempéken, a kiemelt mezőkön kezdenek."),
			["objeto_colocado"] = D("«{0}» placed on the board.", "«{0}» colocado en el tablero.", "«{0}» placé sur le plateau.", "«{0}» auf dem Spielplan platziert.", "«{0}» postawiony na planszy.", "«{0}» colocado no tabuleiro.", "「{0}」がボードに配置されました。", "「{0}」已放置在棋盤上。", "«{0}» posizionato sul tabellone.", "«{0}»이(가) 보드에 배치되었습니다.", "«{0}» размещён на поле.", "«{0}» elhelyezve a táblán."),
		["otra_cosa"] = D("Something else…", "Otra cosa…", "Autre chose…", "Etwas anderes…", "Coś innego…", "Outra coisa…", "其他…", "其他…", "Altro…", "다른 것…", "Другое…", "Valami más…"),
			["nada_de_eso"] = D("None of that", "Nada de eso", "Rien de tout ça", "Nichts davon", "Nic z tego", "Nada disso", "都没有", "都沒有", "Niente di questo", "해당 없음", "Ничего из этого", "Egyik sem"),
			["jugar"] = D("Play", "Jugar", "Jouer", "Spielen", "Graj", "Jogar", "开始游戏", "開始遊戲", "Gioca", "플레이", "Играть", "Játék"),
			["actualizar"] = D("Refresh list", "Actualizar lista", "Actualiser la liste", "Liste aktualisieren", "Odśwież listę", "Atualizar lista", "刷新列表", "重新整理清單", "Aggiorna elenco", "목록 새로 고침", "Обновить список", "Lista frissítése"),
			["carpeta"] = D("Open folder", "Abrir carpeta", "Ouvrir le dossier", "Ordner öffnen", "Otwórz folder", "Abrir pasta", "打开文件夹", "開啟資料夾", "Apri cartella", "폴더 열기", "Открыть папку", "Mappa megnyitása"),
			["cerrar"] = D("Close", "Cerrar", "Fermer", "Schließen", "Zamknij", "Fechar", "关闭", "關閉", "Chiudi", "닫기", "Закрыть", "Bezárás"),
			["anadir"] = D("Add scenario", "Añadir escenario", "Ajouter un scénario", "Szenario hinzufügen", "Dodaj scenariusz", "Adicionar cenário", "添加剧本", "新增劇本", "Aggiungi scenario", "시나리오 추가", "Добавить сценарий", "Küldetés hozzáadása"),
			["elige_archivo"] = D("Pick the .dmap or .dcamp file you want to add", "Elige el archivo .dmap o .dcamp que quieres añadir", "Choisis le fichier .dmap ou .dcamp à ajouter", "Wähle die .dmap- oder .dcamp-Datei zum Hinzufügen", "Wybierz plik .dmap lub .dcamp do dodania", "Escolhe o ficheiro .dmap ou .dcamp que queres adicionar", "选择要添加的 .dmap 或 .dcamp 文件", "選擇要新增的 .dmap 或 .dcamp 檔案", "Scegli il file .dmap o .dcamp da aggiungere", "추가할 .dmap 또는 .dcamp 파일을 고르세요", "Выберите файл .dmap или .dcamp для добавления", "Válaszd ki a hozzáadandó .dmap vagy .dcamp fájlt"),
			["subir"] = D("Up one folder", "Subir una carpeta", "Dossier parent", "Eine Ebene höher", "Folder wyżej", "Pasta acima", "上一级文件夹", "上一層資料夾", "Cartella superiore", "상위 폴더", "На папку выше", "Egy mappával feljebb"),
			["sin_nada_aqui"] = D("Nothing to add in this folder.", "Aquí no hay nada que añadir.", "Rien à ajouter dans ce dossier.", "In diesem Ordner gibt es nichts hinzuzufügen.", "W tym folderze nie ma nic do dodania.", "Não há nada para adicionar nesta pasta.", "此文件夹中没有可添加的内容。", "此資料夾中沒有可新增的內容。", "In questa cartella non c'è nulla da aggiungere.", "이 폴더에는 추가할 것이 없습니다.", "В этой папке нечего добавить.", "Ebben a mappában nincs mit hozzáadni."),
			["anadido"] = D("«{0}» added. It's already in the list.", "«{0}» añadido. Ya está en la lista.", "« {0} » ajouté. Il est déjà dans la liste.", "„{0}“ hinzugefügt. Es steht schon in der Liste.", "Dodano „{0}”. Jest już na liście.", "«{0}» adicionado. Já está na lista.", "已添加《{0}》，它已经在列表中。", "已新增《{0}》，它已經在清單中。", "«{0}» aggiunto. È già nell'elenco.", "«{0}» 추가됨. 이미 목록에 있습니다.", "«{0}» добавлен. Он уже в списке.", "„{0}” hozzáadva. Már a listán van."),
			["no_anadido"] = D("Couldn't add it: {0}", "No he podido añadirlo: {0}", "Impossible de l'ajouter : {0}", "Konnte nicht hinzugefügt werden: {0}", "Nie udało się dodać: {0}", "Não foi possível adicioná-lo: {0}", "无法添加：{0}", "無法新增：{0}", "Impossibile aggiungerlo: {0}", "추가할 수 없습니다: {0}", "Не удалось добавить: {0}", "Nem sikerült hozzáadni: {0}"),
			["no_arranca"] = D("Couldn't start: {0}", "No he podido arrancar: {0}", "Impossible de lancer : {0}", "Start nicht möglich: {0}", "Nie udało się uruchomić: {0}", "Não foi possível iniciar: {0}", "无法开始：{0}", "無法開始：{0}", "Impossibile avviare: {0}", "시작할 수 없습니다: {0}", "Не удалось запустить: {0}", "Nem sikerült elindítani: {0}"),
			["fallo"] = D("Failed to start: {0}", "Fallo al arrancar: {0}", "Échec du lancement : {0}", "Fehler beim Start: {0}", "Błąd uruchamiania: {0}", "Falha ao iniciar: {0}", "启动失败：{0}", "啟動失敗：{0}", "Avvio non riuscito: {0}", "시작 실패: {0}", "Ошибка запуска: {0}", "Az indítás sikertelen: {0}"),
			["no_carpeta"] = D("Couldn't open the folder: {0}", "No he podido abrir la carpeta: {0}", "Impossible d'ouvrir le dossier : {0}", "Ordner konnte nicht geöffnet werden: {0}", "Nie udało się otworzyć folderu: {0}", "Não foi possível abrir a pasta: {0}", "无法打开文件夹：{0}", "無法開啟資料夾：{0}", "Impossibile aprire la cartella: {0}", "폴더를 열 수 없습니다: {0}", "Не удалось открыть папку: {0}", "Nem sikerült megnyitni a mappát: {0}"),
			["informe_guardado"] = D("Report saved: {0} (the folder has been opened)", "Informe guardado: {0} (se ha abierto la carpeta)", "Rapport enregistré : {0} (le dossier a été ouvert)", "Bericht gespeichert: {0} (der Ordner wurde geöffnet)", "Raport zapisany: {0} (folder został otwarty)", "Relatório salvo: {0} (a pasta foi aberta)", "报告已保存：{0}（已打开文件夹）", "報告已儲存：{0}（已開啟資料夾）", "Rapporto salvato: {0} (la cartella è stata aperta)", "보고서 저장됨: {0} (폴더를 열었습니다)", "Отчёт сохранён: {0} (папка открыта)", "Jelentés mentve: {0} (a mappa megnyílt)"),
			["informe_fallo"] = D("The report could not be saved: {0}", "No se pudo guardar el informe: {0}", "Impossible d'enregistrer le rapport : {0}", "Der Bericht konnte nicht gespeichert werden: {0}", "Nie udało się zapisać raportu: {0}", "Não foi possível salvar o relatório: {0}", "无法保存报告：{0}", "無法儲存報告：{0}", "Impossibile salvare il rapporto: {0}", "보고서를 저장할 수 없습니다: {0}", "Не удалось сохранить отчёт: {0}", "A jelentést nem sikerült menteni: {0}"),
			["prueba_ayuda"] = D("TEST MODE · Ctrl+N next room · Ctrl+K defeat all · Ctrl+U use object · Ctrl+W win · Ctrl+Shift+D off", "MODO DE PRUEBA · Ctrl+N siguiente sala · Ctrl+K derrotar a todos · Ctrl+U usar objeto · Ctrl+W ganar · Ctrl+Mayús+D apagar", "MODE TEST · Ctrl+N salle suivante · Ctrl+K tout vaincre · Ctrl+U utiliser un objet · Ctrl+W gagner · Ctrl+Maj+D arrêter", "TESTMODUS · Strg+N nächster Raum · Strg+K alle besiegen · Strg+U Objekt benutzen · Strg+W gewinnen · Strg+Umschalt+D aus", "TRYB TESTOWY · Ctrl+N następna sala · Ctrl+K pokonaj wszystkich · Ctrl+U użyj obiektu · Ctrl+W wygraj · Ctrl+Shift+D wyłącz", "MODO DE TESTE · Ctrl+N próxima sala · Ctrl+K derrotar todos · Ctrl+U usar objeto · Ctrl+W vencer · Ctrl+Shift+D desligar", "测试模式 · Ctrl+N 下一个房间 · Ctrl+K 击败全部 · Ctrl+U 使用物体 · Ctrl+W 获胜 · Ctrl+Shift+D 关闭", "測試模式 · Ctrl+N 下一個房間 · Ctrl+K 擊敗全部 · Ctrl+U 使用物件 · Ctrl+W 獲勝 · Ctrl+Shift+D 關閉", "MODALITÀ PROVA · Ctrl+N stanza successiva · Ctrl+K sconfiggi tutti · Ctrl+U usa oggetto · Ctrl+W vinci · Ctrl+Maiusc+D spegni", "테스트 모드 · Ctrl+N 다음 방 · Ctrl+K 모두 처치 · Ctrl+U 물체 사용 · Ctrl+W 승리 · Ctrl+Shift+D 끄기", "РЕЖИМ ПРОВЕРКИ · Ctrl+N следующая комната · Ctrl+K победить всех · Ctrl+U использовать предмет · Ctrl+W победа · Ctrl+Shift+D выкл.", "TESZT MÓD · Ctrl+N következő szoba · Ctrl+K mindenki legyőzése · Ctrl+U tárgy használata · Ctrl+W győzelem · Ctrl+Shift+D ki"),
			["overlay"] = D("DescentForge {0} running · {1} · F8 to hide", "DescentForge {0} activo · {1} · F8 para ocultar", "DescentForge {0} actif · {1} · F8 pour masquer", "DescentForge {0} aktiv · {1} · F8 zum Ausblenden", "DescentForge {0} działa · {1} · F8, aby ukryć", "DescentForge {0} ativo · {1} · F8 para ocultar", "DescentForge {0} 已启用 · {1} · 按 F8 隐藏", "DescentForge {0} 已啟用 · {1} · 按 F8 隱藏", "DescentForge {0} attivo · {1} · F8 per nascondere", "DescentForge {0} 실행 중 · {1} · F8 키로 숨기기", "DescentForge {0} активен · {1} · F8 — скрыть", "DescentForge {0} aktív · {1} · F8: elrejtés"),
			["mapas_n"] = D("{0} map(s) in CustomMaps", "{0} mapa(s) en CustomMaps", "{0} carte(s) dans CustomMaps", "{0} Karte(n) in CustomMaps", "Mapy w CustomMaps: {0}", "{0} mapa(s) em CustomMaps", "CustomMaps 中有 {0} 张地图", "CustomMaps 中有 {0} 張地圖", "{0} mappa/e in CustomMaps", "CustomMaps에 맵 {0}개", "Карт в CustomMaps: {0}", "{0} pálya a CustomMaps mappában"),
			["no_lee_carpeta"] = D("can't read CustomMaps: {0}", "no se puede leer CustomMaps: {0}", "impossible de lire CustomMaps : {0}", "CustomMaps kann nicht gelesen werden: {0}", "nie można odczytać CustomMaps: {0}", "não é possível ler CustomMaps: {0}", "无法读取 CustomMaps：{0}", "無法讀取 CustomMaps：{0}", "impossibile leggere CustomMaps: {0}", "CustomMaps를 읽을 수 없습니다: {0}", "не удалось прочитать CustomMaps: {0}", "a CustomMaps nem olvasható: {0}"),
			["autor"] = D("by {0}", "de {0}", "par {0}", "von {0}", "autor: {0}", "de {0}", "作者：{0}", "作者：{0}", "di {0}", "제작: {0}", "автор: {0}", "készítette: {0}"),
			["losetas"] = D("{0} tiles", "{0} losetas", "{0} tuiles", "{0} Kacheln", "kafelki: {0}", "{0} peças", "{0} 块地图板", "{0} 塊地圖板", "{0} tessere", "타일 {0}개", "тайлов: {0}", "{0} csempe"),
			["enemigos"] = D("{0} enemies", "{0} enemigos", "{0} ennemis", "{0} Gegner", "wrogowie: {0}", "{0} inimigos", "{0} 个敌人", "{0} 個敵人", "{0} nemici", "적 {0}명", "врагов: {0}", "{0} ellenség"),
			["heroes"] = D("{0}-{1} heroes", "{0}-{1} héroes", "{0}-{1} héros", "{0}-{1} Helden", "bohaterowie: {0}-{1}", "{0}-{1} heróis", "{0}-{1} 名英雄", "{0}-{1} 名英雄", "{0}-{1} eroi", "영웅 {0}~{1}명", "героев: {0}-{1}", "{0}-{1} hős"),
			["nodos"] = D("{0} destinations", "{0} destinos", "{0} destinations", "{0} Ziele", "cele: {0}", "{0} destinos", "{0} 个目的地", "{0} 個目的地", "{0} destinazioni", "목적지 {0}개", "точек: {0}", "{0} úti cél"),
			["exige_acto2"] = D("needs Act 2", "necesita el Acto 2", "nécessite l'Acte 2", "benötigt Akt 2", "wymaga Aktu 2", "requer o Ato 2", "需要第二幕", "需要第二幕", "richiede l'Atto 2", "2막 필요", "нужен Акт 2", "2. felvonás kell"),
			["campanas"] = D("Campaigns", "Campañas", "Campagnes", "Kampagnen", "Kampanie", "Campanhas", "战役", "戰役", "Campagne", "캠페인", "Кампании", "Hadjáratok"),
			["mapas_sueltos"] = D("Single maps", "Mapas sueltos", "Cartes seules", "Einzelkarten", "Pojedyncze mapy", "Mapas avulsos", "单张地图", "單張地圖", "Mappe singole", "단일 지도", "Отдельные карты", "Önálló térképek"),
			["sin_campana_base"] = D("you don't own any campaign to build this on.", "no tienes ninguna campaña del juego sobre la que montar esta.", "vous ne possédez aucune campagne sur laquelle appuyer celle-ci.", "du besitzt keine Kampagne, auf der diese aufbauen könnte.", "nie masz żadnej kampanii, na której można to oprzeć.", "não tens nenhuma campanha em que apoiar esta.", "你没有可作为基础的战役。", "你沒有可作為基礎的戰役。", "non possiedi nessuna campagna su cui basare questa.", "이 캠페인의 기반이 될 캠페인이 없습니다.", "у вас нет кампании, на которой это можно построить.", "nincs olyan hadjáratod, amire ez épülhetne."),
			["campana_sin_inicio"] = D("no destination appears at the start of this campaign.", "ningún destino aparece al empezar esta campaña.", "aucune destination n'apparaît au début de cette campagne.", "zu Beginn dieser Kampagne erscheint kein Ziel.", "na początku tej kampanii nie pojawia się żaden cel.", "nenhum destino aparece no início desta campanha.", "此战役开始时没有任何目的地。", "此戰役開始時沒有任何目的地。", "nessuna destinazione appare all'inizio di questa campagna.", "이 캠페인 시작 시 나타나는 목적지가 없습니다.", "в начале этой кампании не появляется ни одной точки.", "a hadjárat elején egyetlen úti cél sem jelenik meg."),
			["campana_lista"] = D("«{0}» is ready. Its destinations will appear on the world map — go there to play it.", "«{0}» está lista. Sus destinos saldrán en el mapa del mundo: ve allí para jugarla.", "« {0} » est prête. Ses destinations apparaîtront sur la carte du monde.", "«{0}» ist bereit. Ihre Ziele erscheinen auf der Weltkarte.", "«{0}» gotowa. Jej cele pojawią się na mapie świata.", "«{0}» está pronta. Os destinos aparecerão no mapa do mundo.", "《{0}》已就绪。其目的地将出现在世界地图上。", "《{0}》已就緒。其目的地將出現在世界地圖上。", "«{0}» è pronta. Le sue destinazioni appariranno sulla mappa del mondo.", "«{0}» 준비 완료. 목적지가 월드 맵에 표시됩니다.", "«{0}» готова. Её точки появятся на карте мира.", "«{0}» kész. Céljai a világtérképen jelennek meg."),
			["campana_abierta"] = D("Campaign open: {0}", "Campaña abierta: {0}", "Campagne ouverte : {0}", "Kampagne offen: {0}", "Otwarta kampania: {0}", "Campanha aberta: {0}", "已开启战役：{0}", "已開啟戰役：{0}", "Campagna aperta: {0}", "캠페인 진행 중: {0}", "Кампания открыта: {0}", "Megnyitott hadjárat: {0}"),
			["retira_losetas"] = D("Remove from the board: {0}. They go back in the box.", "Retirad del tablero: {0}. Vuelven a la caja.", "Retirez du plateau : {0}. Elles retournent dans la boîte.", "Entfernt vom Spielplan: {0}. Sie kommen zurück in die Schachtel.", "Zdejmijcie z planszy: {0}. Wracają do pudełka.", "Retirem do tabuleiro: {0}. Voltam para a caixa.", "从版图上移除：{0}。放回盒中。", "從版圖上移除：{0}。放回盒中。", "Rimuovete dal tabellone: {0}. Tornano nella scatola.", "보드에서 제거: {0}. 상자로 돌려놓으세요.", "Уберите с поля: {0}. Они возвращаются в коробку.", "Vegyétek le a tábláról: {0}. Visszakerülnek a dobozba."),
			["oro_perdido"] = D("The party lost {0} gold.", "El grupo ha perdido {0} monedas de oro.", "Le groupe a perdu {0} pièces d'or.", "Die Gruppe hat {0} Gold verloren.", "Drużyna straciła {0} sztuk złota.", "O grupo perdeu {0} moedas de ouro.", "队伍失去了 {0} 金币。", "隊伍失去了 {0} 金幣。", "Il gruppo ha perso {0} monete d'oro.", "일행이 금화 {0}개를 잃었습니다.", "Отряд потерял {0} золота.", "A csapat {0} aranyat veszített."),
			["oro_no_habia"] = D("The party had no gold to lose.", "El grupo no tenía oro que perder.", "Le groupe n'avait pas d'or à perdre.", "Die Gruppe hatte kein Gold zu verlieren.", "Drużyna nie miała złota do stracenia.", "O grupo não tinha ouro para perder.", "队伍没有可失去的金币。", "隊伍沒有可失去的金幣。", "Il gruppo non aveva oro da perdere.", "일행에게는 잃을 금화가 없었습니다.", "У отряда не было золота.", "A csapatnak nem volt elveszíthető aranya."),
			["materiales_perdidos"] = D("The party lost: {0}.", "El grupo ha perdido: {0}.", "Le groupe a perdu : {0}.", "Die Gruppe hat verloren: {0}.", "Drużyna straciła: {0}.", "O grupo perdeu: {0}.", "队伍失去了：{0}。", "隊伍失去了：{0}。", "Il gruppo ha perso: {0}.", "일행이 잃은 것: {0}.", "Отряд потерял: {0}.", "A csapat elveszítette: {0}."),
			["materiales_no_habia"] = D("The party had no crafting materials to lose.", "El grupo no tenía materiales que perder.", "Le groupe n'avait pas de matériaux à perdre.", "Die Gruppe hatte keine Materialien zu verlieren.", "Drużyna nie miała materiałów do stracenia.", "O grupo não tinha materiais para perder.", "队伍没有可失去的材料。", "隊伍沒有可失去的材料。", "Il gruppo non aveva materiali da perdere.", "일행에게는 잃을 재료가 없었습니다.", "У отряда не было материалов.", "A csapatnak nem volt elveszíthető alapanyaga."),
			["accion_extra"] = D("The hero may perform an additional action.", "El héroe puede realizar una acción adicional.", "Le héros peut effectuer une action supplémentaire.", "Der Held darf eine zusätzliche Aktion ausführen.", "Bohater może wykonać dodatkową akcję.", "O herói pode realizar uma ação adicional.", "该英雄可以执行一个额外行动。", "該英雄可以執行一個額外行動。", "L'eroe può effettuare un'azione aggiuntiva.", "영웅은 추가 행동을 할 수 있습니다.", "Герой может выполнить дополнительное действие.", "A hős végrehajthat egy további akciót."),
			["escolta_nombre"] = D("the escort", "el protegido", "le protégé", "der Schützling", "podopieczny", "o protegido", "被护送者", "被護送者", "il protetto", "호위 대상", "подопечный", "a védenc"),
			["si"] = D("Yes", "Sí", "Oui", "Ja", "Tak", "Sim", "是", "是", "Sì", "예", "Да", "Igen"),
			["no"] = D("No", "No", "Non", "Nein", "Nie", "Não", "否", "否", "No", "아니요", "Нет", "Nem"),
			["sin_miniatura"] = D("All your {0} miniatures are already on the board: this one does not enter.", "Todas tus miniaturas de {0} ya están en el tablero: esta no entra.", "Toutes vos figurines de {0} sont déjà sur le plateau : celle-ci n'entre pas.", "Alle deine {0}-Miniaturen stehen schon auf dem Spielplan: diese kommt nicht ins Spiel.", "Wszystkie twoje figurki {0} są już na planszy: ta nie wchodzi.", "Todas as suas miniaturas de {0} já estão no tabuleiro: esta não entra.", "你的所有{0}模型都已在版图上：这个不会进场。", "你的所有{0}模型都已在版圖上：這個不會進場。", "Tutte le tue miniature di {0} sono già sul tabellone: questa non entra.", "{0} 미니어처가 모두 이미 보드에 있습니다: 이것은 등장하지 않습니다.", "Все ваши миниатюры «{0}» уже на поле: эта не выходит.", "Az összes {0} figurád már a táblán van: ez nem lép be."),
			["coloca_losetas"] = D("Place {0} new tile(s) on the table", "Colocad {0} loseta(s) nueva(s) en la mesa", "Placez {0} nouvelle(s) tuile(s)", "Legt {0} neue Kachel(n) an", "Połóżcie {0} nowy kafelek/kafelki", "Coloquem {0} nova(s) peça(s)", "放置 {0} 块新地图板", "放置 {0} 塊新地圖板", "Posizionate {0} nuova/e tessera/e", "새 타일 {0}개를 놓으세요", "Положите {0} новых тайла", "Tegyetek le {0} új csempét"),
			["salidas"] = D("Heroes start on:", "Los héroes empiezan en:", "Les héros commencent sur :", "Die Helden beginnen auf:", "Bohaterowie zaczynają na:", "Os heróis começam em:", "英雄起始位置：", "英雄起始位置：", "Gli eroi iniziano su:", "영웅 시작 위치:", "Герои начинают на:", "A hősök itt kezdenek:"),
			["marca_derrota"] = D("DEFEAT", "DERROTA", "DÉFAITE", "NIEDERLAGE", "PORAŻKA", "DERROTA", "失败", "失敗", "SCONFITTA", "패배", "ПОРАЖЕНИЕ", "VERESÉG"),
			["marca_objetivo"] = D("OBJECTIVE", "OBJETIVO", "OBJECTIF", "ZIEL", "CEL", "OBJETIVO", "目标", "目標", "OBIETTIVO", "목표", "ЦЕЛЬ", "CÉL"),
			["botin_oro"] = D("{0} gold", "{0} monedas de oro", "{0} pièces d'or", "{0} Goldmünzen", "{0} sztuk złota", "{0} moedas de ouro", "{0} 金币", "{0} 金幣", "{0} monete d'oro", "금화 {0}개", "{0} золота", "{0} arany"),
			["reparto_elige"] = D("Choose the heroes entering this scenario. It has {0} start spaces.", "Elegid los héroes que entran en este escenario. Tiene {0} puestos de salida.", "Choisissez les héros qui entrent dans ce scénario. Il compte {0} cases de départ.", "Wählt die Helden, die dieses Szenario betreten. Es hat {0} Startfelder.", "Wybierzcie bohaterów wchodzących do tego scenariusza. Ma {0} pól startowych.", "Escolham os heróis que entram neste cenário. Tem {0} espaços de partida.", "选择进入该场景的英雄。此场景有 {0} 个起始格。", "選擇進入該場景的英雄。此場景有 {0} 個起始格。", "Scegliete gli eroi che entrano in questo scenario. Ha {0} caselle di partenza.", "이 시나리오에 들어갈 영웅을 선택하세요. 시작 칸이 {0}개 있습니다.", "Выберите героев для этого сценария. В нём {0} стартовых клеток.", "Válasszátok ki a pályára lépő hősöket. {0} kezdőmező van rajta."),
			["sin_tablero"] = D("The map's board could not be set up, so nothing else was placed. Leave and launch the map again.", "El tablero del mapa no se ha podido poner, así que no se ha colocado nada más. Sal y vuelve a lanzar el mapa.", "Le plateau de la carte n'a pas pu être mis en place, rien d'autre n'a été placé. Quittez et relancez la carte.", "Der Spielplan der Karte konnte nicht aufgebaut werden, daher wurde nichts weiter platziert. Verlasst die Partie und startet die Karte erneut.", "Nie udało się rozłożyć planszy mapy, więc nic więcej nie zostało umieszczone. Wyjdź i uruchom mapę ponownie.", "O tabuleiro do mapa não pôde ser montado, então nada mais foi colocado. Saia e lance o mapa novamente.", "无法布置该地图的板面，因此没有放置其他内容。请退出并重新启动地图。", "無法佈置該地圖的板面，因此沒有放置其他內容。請退出並重新啟動地圖。", "Non è stato possibile allestire il tabellone della mappa, quindi non è stato posizionato nient'altro. Esci e rilancia la mappa.", "맵의 판을 배치하지 못해 다른 것도 배치되지 않았습니다. 나갔다가 맵을 다시 실행하세요.", "Не удалось разложить поле карты, поэтому больше ничего не размещено. Выйдите и запустите карту заново.", "A pálya tábláját nem sikerült felépíteni, így semmi más nem került ki. Lépj ki, és indítsd újra a pályát."),
			["en_la_mesa"] = D("On the table:", "En la mesa:", "Sur la table :", "Auf dem Tisch:", "Na stole:", "Na mesa:", "在桌面上：", "在桌面上：", "Sul tavolo:", "테이블에서:", "На столе:", "Az asztalon:"),
			["elige_enemigo"] = D("Choose an enemy.", "Elegid un enemigo.", "Choisissez un ennemi.", "Wählt einen Gegner.", "Wybierzcie wroga.", "Escolhei um inimigo.", "选择一个敌人。", "選擇一個敵人。", "Scegliete un nemico.", "적을 선택하세요.", "Выберите врага.", "Válasszatok egy ellenséget."),
			["marca_opcional"] = D("OPTIONAL", "OPCIONAL", "OPTIONNEL", "OPTIONAL", "OPCJONALNY", "OPCIONAL", "可选", "可選", "OPZIONALE", "선택", "ДОПОЛНИТЕЛЬНО", "OPCIONÁLIS"),
			["opcional_cumplido"] = D("Optional objective met: {0}", "Objetivo opcional cumplido: {0}", "Objectif optionnel atteint : {0}", "Optionales Ziel erreicht: {0}", "Cel opcjonalny osiągnięty: {0}", "Objetivo opcional cumprido: {0}", "已完成可选目标：{0}", "已完成可選目標：{0}", "Obiettivo opzionale raggiunto: {0}", "선택 목표 달성: {0}", "Дополнительная цель выполнена: {0}", "Opcionális cél teljesítve: {0}"),
			["confirmar_derrota"] = D("If that has happened, the mission is lost right now. Are you sure?", "Si eso ha pasado, la misión se pierde aquí mismo. ¿Seguro?", "Si c'est arrivé, la mission est perdue immédiatement. Confirmer ?", "Wenn das passiert ist, ist die Mission sofort verloren. Sicher?", "Jeśli tak się stało, misja jest natychmiast przegrana. Na pewno?", "Se isso aconteceu, a missão está perdida agora. Tem certeza?", "如果确实如此，任务立即失败。确定吗？", "如果確實如此，任務立即失敗。確定嗎？", "Se è successo, la missione è persa adesso. Sicuro?", "그렇다면 임무는 지금 실패합니다. 확실합니까?", "Если это произошло, миссия проиграна. Вы уверены?", "Ha ez megtörtént, a küldetés most elveszett. Biztos?"),
			["confirmar_objetivo"] = D("If that has happened, the mission is won right now. Are you sure?", "Si eso ha pasado, la misión se gana aquí mismo. ¿Seguro?", "Si c'est arrivé, la mission est gagnée immédiatement. Confirmer ?", "Wenn das passiert ist, ist die Mission sofort gewonnen. Sicher?", "Jeśli tak się stało, misja jest natychmiast wygrana. Na pewno?", "Se isso aconteceu, a missão está ganha agora. Tem certeza?", "如果确实如此，任务立即完成。确定吗？", "如果確實如此，任務立即完成。確定嗎？", "Se è successo, la missione è vinta adesso. Sicuro?", "그렇다면 임무는 지금 완료됩니다. 확실합니까?", "Если это произошло, миссия выиграна. Вы уверены?", "Ha ez megtörtént, a küldetés most sikerült. Biztos?"),
			["si_seguro"] = D("Yes, that happened", "Sí, ha pasado", "Oui, c'est arrivé", "Ja, das ist passiert", "Tak, tak się stało", "Sim, aconteceu", "是的，发生了", "是的，發生了", "Sì, è successo", "네, 있었습니다", "Да, произошло", "Igen, megtörtént"),
			["no_volver"] = D("No, go back", "No, volver", "Non, revenir", "Nein, zurück", "Nie, wróć", "Não, voltar", "不，返回", "不，返回", "No, torna indietro", "아니요, 돌아가기", "Нет, назад", "Nem, vissza"),
			["fin_encuentro"] = D("End of the encounter.", "Fin del encuentro.", "Fin de la rencontre.", "Ende der Begegnung.", "Koniec starcia.", "Fim do encontro.", "遭遇战结束。", "遭遇戰結束。", "Fine dello scontro.", "조우 종료.", "Конец столкновения.", "A találkozás vége."),
			["nada_que_declarar"] = D("Nothing to declare right now.", "Ahora mismo no hay nada que declarar.", "Rien à déclarer pour le moment.", "Gerade gibt es nichts zu melden.", "W tej chwili nie ma nic do zgłoszenia.", "De momento não há nada a declarar.", "目前没有需要声明的事情。", "目前沒有需要聲明的事情。", "Al momento non c'è nulla da dichiarare.", "지금은 알릴 것이 없습니다.", "Сейчас нечего объявлять.", "Most nincs mit bejelenteni."),
			["ha_pasado"] = D("Has this happened?", "¿Ha pasado esto?", "Est-ce arrivé ?", "Ist das passiert?", "Czy to się stało?", "Isto aconteceu?", "发生了吗？", "發生了嗎？", "È successo?", "이런 일이 있었나요?", "Это произошло?", "Megtörtént?"),
			["ev_hero_area"] = D("A hero entered the area", "Un héroe ha entrado en la zona", "Un héros est entré dans la zone", "Ein Held hat den Bereich betreten", "Bohater wszedł do strefy", "Um herói entrou na zona", "英雄进入了区域", "英雄進入了區域", "Un eroe è entrato nell'area", "영웅이 구역에 진입했다", "Герой вошёл в зону", "Egy hős belépett a területre"),
			["ev_hero_cell"] = D("A hero stepped on the space", "Un héroe ha pisado la casilla", "Un héros a marché sur la case", "Ein Held hat das Feld betreten", "Bohater wszedł na pole", "Um herói pisou na casa", "英雄踏上了格子", "英雄踏上了格子", "Un eroe è entrato nella casella", "영웅이 칸을 밟았다", "Герой ступил на клетку", "Egy hős rálépett a mezőre"),
			["ev_all_heroes_area"] = D("All heroes are in the area", "Todos los héroes están en la zona", "Tous les héros sont dans la zone", "Alle Helden sind im Bereich", "Wszyscy bohaterowie są w strefie", "Todos os heróis estão na zona", "所有英雄都在区域内", "所有英雄都在區域內", "Tutti gli eroi sono nell'area", "모든 영웅이 구역에 있다", "Все герои в зоне", "Minden hős a területen van"),
			["ev_hero_leaves"] = D("A hero left the area", "Un héroe ha salido de la zona", "Un héros a quitté la zone", "Ein Held hat den Bereich verlassen", "Bohater opuścił strefę", "Um herói saiu da zona", "英雄离开了区域", "英雄離開了區域", "Un eroe ha lasciato l'area", "영웅이 구역을 벗어났다", "Герой покинул зону", "Egy hős elhagyta a területet"),
			["ev_hero_specific"] = D("That hero entered the area", "Ese héroe ha entrado en la zona", "Ce héros est entré dans la zone", "Dieser Held hat den Bereich betreten", "Ten bohater wszedł do strefy", "Esse herói entrou na zona", "该英雄进入了区域", "該英雄進入了區域", "Quell'eroe è entrato nell'area", "그 영웅이 구역에 진입했다", "Этот герой вошёл в зону", "Az a hős belépett a területre"),
			["ev_hero_defeated"] = D("A hero was defeated", "Ha caído un héroe", "Un héros est tombé", "Ein Held wurde besiegt", "Bohater został pokonany", "Um herói foi derrotado", "一名英雄被击败", "一名英雄被擊敗", "Un eroe è stato sconfitto", "영웅이 쓰러졌다", "Герой повержен", "Egy hős elesett"),
			["ev_hero_health"] = D("A hero is badly wounded", "Un héroe está malherido", "Un héros est gravement blessé", "Ein Held ist schwer verwundet", "Bohater jest ciężko ranny", "Um herói está gravemente ferido", "一名英雄身受重伤", "一名英雄身受重傷", "Un eroe è gravemente ferito", "영웅이 크게 다쳤다", "Герой тяжело ранен", "Egy hős súlyosan sérült"),
			["ev_party_health"] = D("The party is badly wounded", "El grupo está malherido", "Le groupe est mal en point", "Die Gruppe ist schwer angeschlagen", "Drużyna jest ciężko ranna", "O grupo está gravemente ferido", "队伍伤势严重", "隊伍傷勢嚴重", "Il gruppo è malridotto", "일행이 크게 다쳤다", "Отряд тяжело ранен", "A csapat súlyosan sérült"),
			["ev_hero_fire"] = D("A hero is on fire", "Un héroe está en llamas", "Un héros est en feu", "Ein Held brennt", "Bohater płonie", "Um herói está em chamas", "一名英雄着火了", "一名英雄著火了", "Un eroe è in fiamme", "영웅에게 불이 붙었다", "Герой горит", "Egy hős lángol"),
			["ev_interacted"] = D("The object was used", "Se ha usado el objeto", "L'objet a été utilisé", "Das Objekt wurde benutzt", "Użyto obiektu", "O objeto foi usado", "使用了该物件", "使用了該物件", "L'oggetto è stato usato", "물체를 사용했다", "Объект использован", "A tárgyat használták"),
			["ev_door"] = D("The door was opened", "Se ha abierto la puerta", "La porte a été ouverte", "Die Tür wurde geöffnet", "Drzwi zostały otwarte", "A porta foi aberta", "门被打开了", "門被打開了", "La porta è stata aperta", "문이 열렸다", "Дверь открыта", "Az ajtó kinyílt"),
			["ev_chest"] = D("The chest was opened", "Se ha abierto el cofre", "Le coffre a été ouvert", "Die Truhe wurde geöffnet", "Skrzynia została otwarta", "O baú foi aberto", "宝箱被打开了", "寶箱被打開了", "Lo scrigno è stato aperto", "상자를 열었다", "Сундук открыт", "A ládát kinyitották"),
			["ev_item"] = D("The item was obtained", "Se ha conseguido el objeto", "L'objet a été obtenu", "Der Gegenstand wurde erlangt", "Zdobyto przedmiot", "O item foi obtido", "获得了物品", "獲得了物品", "L'oggetto è stato ottenuto", "아이템을 획득했다", "Предмет получен", "A tárgy megszerezve"),
			["ev_enemy_activated"] = D("An enemy activated", "Se ha activado un enemigo", "Un ennemi s'est activé", "Ein Gegner wurde aktiviert", "Wróg się aktywował", "Um inimigo ativou", "敌人激活了", "敵人啟動了", "Un nemico si è attivato", "적이 활성화되었다", "Враг активировался", "Egy ellenség aktiválódott"),
			["ev_enemy_area"] = D("An enemy entered the area", "Un enemigo ha entrado en la zona", "Un ennemi est entré dans la zone", "Ein Gegner hat den Bereich betreten", "Wróg wszedł do strefy", "Um inimigo entrou na zona", "敌人进入了区域", "敵人進入了區域", "Un nemico è entrato nell'area", "적이 구역에 진입했다", "Враг вошёл в зону", "Egy ellenség belépett a területre"),
			["accion_startFire"] = D("Fire breaks out in the area: place fire tokens", "Se declara un fuego en la zona: poned fichas de fuego", "Un incendie se déclare dans la zone : placez des jetons de feu", "In dem Bereich bricht Feuer aus: legt Feuermarker", "W obszarze wybucha pożar: połóżcie żetony ognia", "Começa um fogo na área: coloquem fichas de fogo", "该区域起火：放置火焰标记", "該區域起火：放置火焰標記", "Scoppia un incendio nella zona: mettete i segnalini fuoco", "구역에 불이 붙습니다: 화염 토큰을 놓으세요", "В зоне вспыхивает пожар: положите жетоны огня", "Tűz üt ki a területen: tegyetek le tűzjelzőket"),
			["accion_removeGold"] = D("The party loses gold", "El grupo pierde oro", "Le groupe perd de l'or", "Die Gruppe verliert Gold", "Drużyna traci złoto", "O grupo perde ouro", "队伍失去金币", "隊伍失去金幣", "Il gruppo perde oro", "일행이 금화를 잃습니다", "Отряд теряет золото", "A csapat aranyat veszít"),
			["accion_removeRandomMaterial"] = D("The party loses random crafting materials", "El grupo pierde materiales al azar", "Le groupe perd des matériaux au hasard", "Die Gruppe verliert zufällige Materialien", "Drużyna traci losowe materiały", "O grupo perde materiais ao acaso", "队伍随机失去材料", "隊伍隨機失去材料", "Il gruppo perde materiali a caso", "일행이 무작위 재료를 잃습니다", "Отряд теряет случайные материалы", "A csapat véletlen alapanyagokat veszít"),
			["accion_damageHero"] = D("One hero takes damage", "Un héroe recibe daño", "Un héros subit des dégâts", "Ein Held erleidet Schaden", "Bohater otrzymuje obrażenia", "Um herói sofre dano", "一名英雄受到伤害", "一名英雄受到傷害", "Un eroe subisce danni", "영웅이 피해를 받는다", "Герой получает урон", "Egy hős sebződik"),
			["accion_damageRandomHero"] = D("A random hero takes damage", "Un héroe al azar recibe daño", "Un héros au hasard subit des dégâts", "Ein zufälliger Held erleidet Schaden", "Losowy bohater otrzymuje obrażenia", "Um herói ao acaso sofre dano", "随机一名英雄受到伤害", "隨機一名英雄受到傷害", "Un eroe a caso subisce danni", "무작위 영웅이 피해를 받는다", "Случайный герой получает урон", "Egy véletlen hős sebződik"),
			["accion_healHeroes"] = D("The heroes recover", "Los héroes se curan", "Les héros récupèrent", "Die Helden erholen sich", "Bohaterowie się leczą", "Os heróis recuperam-se", "英雄恢复", "英雄恢復", "Gli eroi recuperano", "영웅들이 회복한다", "Герои восстанавливаются", "A hősök gyógyulnak"),
			["accion_moveHeroes"] = D("Move the heroes to the area", "Mueve a los héroes a la zona", "Déplacez les héros vers la zone", "Bewegt die Helden in den Bereich", "Przesuń bohaterów do strefy", "Movam os heróis para a zona", "把英雄移动到该区域", "把英雄移動到該區域", "Spostate gli eroi nell'area", "영웅들을 구역으로 옮기세요", "Переместите героев в зону", "Vidd a hősöket a területre"),
			["accion_moveHero"] = D("Move that hero", "Mueve a ese héroe", "Déplacez ce héros", "Bewegt diesen Helden", "Przesuń tego bohatera", "Movam esse herói", "移动该英雄", "移動該英雄", "Spostate quell'eroe", "그 영웅을 옮기세요", "Переместите этого героя", "Vidd azt a hőst"),
			["accion_setHeroOnFire"] = D("A hero catches fire", "Un héroe se prende fuego", "Un héros prend feu", "Ein Held fängt Feuer", "Bohater zaczyna płonąć", "Um herói pega fogo", "一名英雄着火", "一名英雄著火", "Un eroe prende fuoco", "영웅에게 불이 붙는다", "Герой загорается", "Egy hős lángra kap"),
			["accion_removeItem"] = D("Discard that item", "Descartad ese objeto", "Défaussez cet objet", "Legt diesen Gegenstand ab", "Odrzućcie ten przedmiot", "Descartem esse item", "弃掉该物品", "棄掉該物品", "Scartate quell'oggetto", "그 아이템을 버리세요", "Сбросьте этот предмет", "Dobjátok el azt a tárgyat"),
			["accion_giveRecipe"] = D("Write that recipe down in the party's book", "Apuntad esa receta en el libro del grupo", "Notez cette recette dans le livre du groupe", "Schreibt dieses Rezept ins Buch der Gruppe", "Zapiszcie ten przepis w księdze drużyny", "Anotem essa receita no livro do grupo", "把这个配方记到队伍的手册上", "把這個配方記到隊伍的手冊上", "Annotate quella ricetta nel libro del gruppo", "그 제조법을 파티 수첩에 적으세요", "Запишите этот рецепт в книгу отряда", "Írjátok fel azt a receptet a csapat könyvébe"),
			["accion_removeMaterials"] = D("Hand over those crafting materials", "Entregad esos materiales de fabricación", "Rendez ces matériaux d'artisanat", "Gebt diese Handwerksmaterialien ab", "Oddajcie te materiały rzemieślnicze", "Entreguem esses materiais de fabrico", "交出这些制作材料", "交出這些製作材料", "Consegnate quei materiali da fabbricazione", "그 제작 재료를 넘기세요", "Отдайте эти материалы для крафта", "Adjátok át azokat a nyersanyagokat"),
			["accion_blockRandomSpawn"] = D("That enemy no longer shows up in random spawns", "Ese enemigo ya no sale en las generaciones al azar", "Cet ennemi n'apparaît plus dans les apparitions aléatoires", "Dieser Gegner erscheint nicht mehr bei zufälligen Verstärkungen", "Ten wróg nie pojawia się już w losowych przywołaniach", "Esse inimigo já não aparece nas gerações aleatórias", "该敌人不再出现在随机生成中", "該敵人不再出現在隨機生成中", "Quel nemico non compare più tra i nemici casuali", "그 적은 더 이상 무작위 등장에 나오지 않습니다", "Этот враг больше не появляется при случайном подкреплении", "Az az ellenség többé nem bukkan fel a véletlen megjelenéseknél"),
			["accion_unblockRandomSpawn"] = D("That enemy can show up in random spawns again", "Ese enemigo vuelve a poder salir en las generaciones al azar", "Cet ennemi peut à nouveau apparaître aléatoirement", "Dieser Gegner kann wieder zufällig erscheinen", "Ten wróg znów może pojawiać się losowo", "Esse inimigo volta a poder aparecer nas gerações aleatórias", "该敌人可以再次出现在随机生成中", "該敵人可以再次出現在隨機生成中", "Quel nemico può tornare a comparire tra i nemici casuali", "그 적은 다시 무작위 등장에 나올 수 있습니다", "Этот враг снова может появляться при случайном подкреплении", "Az az ellenség újra felbukkanhat a véletlen megjelenéseknél"),
			["accion_reduceThreat"] = D("Lower the threat", "Bajad la amenaza", "Réduisez la menace", "Senkt die Bedrohung", "Zmniejszcie zagrożenie", "Reduzam a ameaça", "降低威胁", "降低威脅", "Riducete la minaccia", "위협을 낮추세요", "Снизьте угрозу", "Csökkentsétek a fenyegetést"),
			["accion_setEnemyTarget"] = D("That enemy changes target", "Ese enemigo cambia de objetivo", "Cet ennemi change de cible", "Dieser Gegner wechselt das Ziel", "Ten wróg zmienia cel", "Esse inimigo muda de alvo", "该敌人改变目标", "該敵人改變目標", "Quel nemico cambia bersaglio", "그 적이 목표를 바꾼다", "Этот враг меняет цель", "Az az ellenség célt vált"),
			["accion_outlineObject"] = D("Point out that object", "Fijaos en ese objeto", "Repérez cet objet", "Achtet auf dieses Objekt", "Zwróćcie uwagę na ten obiekt", "Reparem nesse objeto", "注意该物件", "注意該物件", "Fate caso a quell'oggetto", "그 물체를 주목하세요", "Обратите внимание на объект", "Figyeljetek arra a tárgyra"),
			["accion_playCutscene"] = D("Play the scene from the app", "Poned la escena desde la app", "Lancez la scène depuis l'app", "Spielt die Szene in der App ab", "Odtwórzcie scenę w aplikacji", "Reproduzam a cena na app", "在应用中播放该场景", "在應用中播放該場景", "Riproducete la scena dall'app", "앱에서 장면을 재생하세요", "Включите сцену в приложении", "Játsszátok le a jelenetet"),
			["accion_showEnemyActivation"] = D("Read that enemy's activation card", "Leed la carta de activación de ese enemigo", "Lisez la carte d'activation de cet ennemi", "Lest die Aktivierungskarte dieses Gegners", "Przeczytajcie kartę aktywacji tego wroga", "Leiam a carta de ativação desse inimigo", "阅读该敌人的激活卡", "閱讀該敵人的啟動卡", "Leggete la carta attivazione di quel nemico", "그 적의 활성화 카드를 읽으세요", "Прочитайте карту активации этого врага", "Olvassátok el az ellenség aktiválókártyáját"),
			["derrota_npc_defeated"] = D("The escorted ally fell", "Ha caído el aliado al que escoltabais", "L'allié escorté est tombé", "Der eskortierte Verbündete ist gefallen", "Eskortowany sojusznik padł", "O aliado escoltado caiu", "被护送的盟友倒下了", "被護送的盟友倒下了", "L'alleato scortato è caduto", "호위하던 아군이 쓰러졌다", "Сопровождаемый союзник пал", "Az kísért szövetséges elesett"),
			["derrota_object_destroyed"] = D("The object you were protecting was destroyed", "Han destruido el objeto que protegíais", "L'objet protégé a été détruit", "Das geschützte Objekt wurde zerstört", "Chroniony obiekt został zniszczony", "O objeto protegido foi destruído", "被保护的物件被摧毁了", "被保護的物件被摧毀了", "L'oggetto protetto è stato distrutto", "지키던 물체가 파괴되었다", "Защищаемый объект уничтожен", "A védett tárgy megsemmisült"),
			["derrota_enemy_reaches_area"] = D("An enemy reached the area", "Un enemigo ha llegado a la zona", "Un ennemi a atteint la zone", "Ein Gegner hat den Bereich erreicht", "Wróg dotarł do strefy", "Um inimigo chegou à zona", "敌人抵达了区域", "敵人抵達了區域", "Un nemico ha raggiunto l'area", "적이 구역에 도달했다", "Враг достиг зоны", "Egy ellenség elérte a területet"),
			["derrota_alarm_raised"] = D("The alarm was raised", "Ha sonado la alarma", "L'alarme a été donnée", "Der Alarm wurde ausgelöst", "Podniesiono alarm", "O alarme soou", "警报响了", "警報響了", "È scattato l'allarme", "경보가 울렸다", "Поднялась тревога", "Megszólalt a riadó"),
			["derrota_item_lost"] = D("The key item was lost", "Se ha perdido el objeto clave", "L'objet clé a été perdu", "Der Schlüsselgegenstand ging verloren", "Kluczowy przedmiot przepadł", "O item essencial perdeu-se", "关键物品丢失了", "關鍵物品遺失了", "L'oggetto chiave è andado perduto", "핵심 아이템을 잃었다", "Ключевой предмет потерян", "A kulcsfontosságú tárgy elveszett"),
			["derrota_ritual_completed"] = D("The enemy ritual was completed", "El rito enemigo se ha completado", "Le rituel ennemi s'est achevé", "Das feindliche Ritual wurde vollendet", "Wrogi rytuał dobiegł końca", "O ritual inimigo completou-se", "敌人的仪式完成了", "敵人的儀式完成了", "Il rito nemico si è compiuto", "적의 의식이 완성되었다", "Вражеский ритуал завершён", "Az ellenséges szertartás beteljesedett"),
			["derrota_hero_seen"] = D("The heroes were spotted", "Os han visto", "Les héros ont été repérés", "Die Helden wurden entdeckt", "Bohaterowie zostali zauważeni", "Os heróis foram vistos", "英雄被发现了", "英雄被發現了", "Gli eroi sono stati scoperti", "영웅들이 발각되었다", "Героев заметили", "Észrevették a hősöket"),
			["accion_damageHeroes"] = D("Each hero takes damage", "Cada héroe recibe daño", "Chaque héros subit des dégâts", "Jeder Held erleidet Schaden", "Każdy bohater otrzymuje obrażenia", "Cada herói sofre dano", "每名英雄受到伤害", "每名英雄受到傷害", "Ogni eroe subisce danni", "각 영웅이 피해를 받는다", "Каждый герой получает урон", "Minden hős sebződik"),
			["mision_por_revelar"] = D("Explore: the final mission is yet to be revealed.", "Explorad: la misión aún está por revelar.", "Explorez : la mission reste à révéler.", "Erkundet: Die Mission wird noch enthüllt.", "Eksplorujcie: misja nie została jeszcze ujawniona.", "Explorem: a missão ainda vai ser revelada.", "探索吧：任务尚未揭晓。", "探索吧：任務尚未揭曉。", "Esplorate: la missione deve ancora essere rivelata.", "탐험하라: 임무는 아직 밝혀지지 않았다.", "Исследуйте: задание ещё не раскрыто.", "Fedezzétek fel: a küldetés még nem derült ki."),
			["puerta_cerrada"] = D("The door will not open.", "La puerta no se abre.", "La porte ne s'ouvre pas.", "Die Tür lässt sich nicht öffnen.", "Drzwi nie chcą się otworzyć.", "A porta não abre.", "门打不开。", "門打不開。", "La porta non si apre.", "문이 열리지 않는다.", "Дверь не открывается.", "Az ajtó nem nyílik ki."),
			["puerta_abierta"] = D("Remove the door token.", "Retirad la ficha de puerta.", "Retirez le jeton de porte.", "Entfernt den Türmarker.", "Usuńcie żeton drzwi.", "Removam a ficha de porta.", "移除门板件。", "移除門板件。", "Rimuovete la tessera porta.", "문 토큰을 제거하세요.", "Уберите жетон двери.", "Távolítsátok el az ajtójelölőt."),
			["accion_lockDoor"] = D("Lock the door on the board", "Cerrad con llave la puerta del tablero", "Verrouillez la porte sur le plateau", "Verschließt die Tür auf dem Spielplan", "Zamknijcie drzwi na planszy na klucz", "Tranquem a porta no tabuleiro", "锁上板面上的门", "鎖上板面上的門", "Chiudete a chiave la porta sul tabellone", "판 위의 문을 잠그세요", "Заприте дверь на поле", "Zárjátok be az ajtót a táblán"),
			["accion_unlockDoor"] = D("Unlock the door on the board", "Quitad la llave de la puerta del tablero", "Déverrouillez la porte sur le plateau", "Schließt die Tür auf dem Spielplan auf", "Otwórzcie zamek drzwi na planszy", "Destranquem a porta no tabuleiro", "解开板面上门的锁", "解開板面上門的鎖", "Aprite la serratura della porta sul tabellone", "판 위의 문 잠금을 푸세요", "Отоприте дверь на поле", "Nyissátok ki az ajtó zárját a táblán"),
			["accion_openDoor"] = D("Open the door on the board", "Abrid la puerta en el tablero", "Ouvrez la porte sur le plateau", "Öffnet die Tür auf dem Spielplan", "Otwórzcie drzwi na planszy", "Abram a porta no tabuleiro", "打开板面上的门", "打開板面上的門", "Aprite la porta sul tabellone", "판 위의 문을 여세요", "Откройте дверь на поле", "Nyissátok ki az ajtót a táblán"),
			["accion_closeDoor"] = D("Close the door on the board", "Cerrad la puerta en el tablero", "Fermez la porte sur le plateau", "Schließt die Tür auf dem Spielplan", "Zamknijcie drzwi na planszy", "Fechem a porta no tabuleiro", "关上板面上的门", "關上板面上的門", "Chiudete la porta sul tabellone", "판 위의 문을 닫으세요", "Закройте дверь на поле", "Csukjátok be az ajtót a táblán"),
			["accion_giveLoot"] = D("Draw the loot card", "Robad la carta de botín", "Piochez la carte de butin", "Zieht die Beutekarte", "Dobierzcie kartę łupu", "Comprem a carta de tesouro", "抽取战利品卡", "抽取戰利品卡", "Pescate la carta bottino", "전리품 카드를 뽑으세요", "Возьмите карту добычи", "Húzzatok zsákmánykártyát"),
			["minutos"] = D("~{0} min", "~{0} min", "~{0} min", "~{0} Min.", "~{0} min", "~{0} min", "约 {0} 分钟", "約 {0} 分鐘", "~{0} min", "약 {0}분", "~{0} мин", "~{0} perc"),
			["sin_escena_base"] = D("there is no game quest I can use as a base scene.", "no hay ninguna misión del juego que pueda usar como escena base.", "aucune quête du jeu ne peut servir de scène de base.", "es gibt keine Spielmission, die ich als Basisszene verwenden kann.", "nie ma misji, której mógłbym użyć jako sceny bazowej.", "não há nenhuma missão do jogo que eu possa usar como cena base.", "找不到可用作基础场景的游戏任务。", "找不到可用作基礎場景的遊戲任務。", "non c'è nessuna missione del gioco da usare come scena base.", "기본 장면으로 사용할 수 있는 퀘스트가 없습니다.", "нет ни одного задания игры, пригодного как базовая сцена.", "nincs olyan küldetés, amelyet alapjelenetként használhatnék."),
			["coloca_objetos"] = D("Place these tokens (column, row):", "Coloca estas fichas (columna, fila):", "Placez ces jetons (colonne, ligne) :", "Lege diese Marker aus (Spalte, Reihe):", "Połóż te żetony (kolumna, rząd):", "Coloque estas fichas (coluna, linha):", "请放置这些标记（列，行）：", "請放置這些標記（列，行）：", "Posiziona questi segnalini (colonna, riga):", "다음 토큰을 놓으세요 (열, 행):", "Разложите эти жетоны (столбец, ряд):", "Helyezd el ezeket a jelzőket (oszlop, sor):"),
			["objetivo_cumplido"] = D("Objective met: {0}", "Objetivo cumplido: {0}", "Objectif atteint : {0}", "Ziel erreicht: {0}", "Cel osiągnięty: {0}", "Objetivo cumprido: {0}", "已达成目标：{0}", "已達成目標：{0}", "Obiettivo raggiunto: {0}", "목표 달성: {0}", "Цель выполнена: {0}", "Cél teljesítve: {0}"),
			["objetivo_generico"] = D("the map objective", "el objetivo del mapa", "l'objectif de la carte", "das Ziel der Karte", "cel mapy", "o objetivo do mapa", "地图目标", "地圖目標", "l'obiettivo della mappa", "맵 목표", "цель карты", "a pálya célja"),
			["usar_objeto"] = D("Used on the table:", "Se ha usado en la mesa:", "Utilisé sur la table :", "Am Tisch benutzt:", "Użyto na stole:", "Usado na mesa:", "已在桌面上使用：", "已在桌面上使用：", "Usato sul tavolo:", "테이블에서 사용됨:", "Использовано на столе:", "Az asztalon használva:"),
			["obj_chest"] = D("Chest", "Cofre", "Coffre", "Truhe", "Skrzynia", "Baú", "宝箱", "寶箱", "Forziere", "상자", "Сундук", "Láda"),
			["obj_shelf"] = D("Shelf", "Estantería", "Étagère", "Regal", "Półka", "Prateleira", "架子", "架子", "Scaffale", "선반", "Полка", "Polc"),
			["obj_lectern"] = D("Lectern", "Atril", "Lutrin", "Lesepult", "Pulpit", "Atril", "讲台", "講臺", "Leggio", "독서대", "Аналой", "Olvasóállvány"),
			["obj_well"] = D("Well", "Pozo", "Puits", "Brunnen", "Studnia", "Poço", "水井", "水井", "Pozzo", "우물", "Колодец", "Kút"),
			["obj_cauldron"] = D("Cauldron", "Caldero", "Chaudron", "Kessel", "Kocioł", "Caldeirão", "大锅", "大鍋", "Calderone", "가마솥", "Котёл", "Üst"),
			["obj_door"] = D("Door", "Puerta", "Porte", "Tür", "Drzwi", "Porta", "门", "門", "Porta", "문", "Дверь", "Ajtó"),
			["obj_sighttoken"] = D("Point of interest", "Punto de interés", "Point d'intérêt", "Sehenswürdigkeit", "Punkt zainteresowania", "Ponto de interesse", "关注点", "關注點", "Punto d'interesse", "관심 지점", "Точка интереса", "Érdekes pont"),
			["obj_bell"] = D("Bell", "Campana", "Cloche", "Glocke", "Dzwon", "Sino", "钟", "鐘", "Campana", "종", "Колокол", "Harang"),
			["obj_bloodshrine"] = D("Blood shrine", "Altar de sangre", "Autel de sang", "Blutschrein", "Krwawa kapliczka", "Santuário de sangue", "血之圣坛", "血之聖壇", "Altare di sangue", "피의 제단", "Кровавый алтарь", "Vérszentély"),
			["obj_fire"] = D("Fire", "Fuego", "Feu", "Feuer", "Ogień", "Fogo", "火焰", "火焰", "Fuoco", "불", "Огонь", "Tűz"),
			["obj_ladder"] = D("Ladder", "Escala", "Échelle", "Leiter", "Drabina", "Escada", "梯子", "梯子", "Scala", "사다리", "Лестница", "Létra"),
			["obj_statue"] = D("Statue", "Estatua", "Statue", "Statue", "Posąg", "Estátua", "雕像", "雕像", "Statua", "조각상", "Статуя", "Szobor"),
			["obj_wagon"] = D("Wagon", "Carro", "Chariot", "Wagen", "Wóz", "Carroça", "货车", "貨車", "Carro", "수레", "Повозка", "Szekér"),
			["obj_vault"] = D("Vault", "Arcón", "Chambre forte", "Gewölbe", "Skarbiec", "Cofre-forte", "金库", "金庫", "Cripta", "금고", "Хранилище", "Páncélterem"),
			["obj_platform"] = D("Platform", "Plataforma", "Plateforme", "Plattform", "Platforma", "Plataforma", "平台", "平臺", "Piattaforma", "발판", "Платформа", "Emelvény"),
			["coloca"] = D("Place these miniatures (column, row):", "Coloca estas miniaturas (columna, fila):", "Placez ces figurines (colonne, ligne) :", "Stelle diese Figuren auf (Spalte, Reihe):", "Ustaw te figurki (kolumna, rząd):", "Coloque estas miniaturas (coluna, linha):", "请放置这些模型（列，行）：", "請放置這些模型（列，行）：", "Posiziona queste miniature (colonna, riga):", "다음 미니어처를 놓으세요 (열, 행):", "Расставьте эти фигурки (столбец, ряд):", "Helyezd el ezeket a figurákat (oszlop, sor):"),
			["faltan_heroes"] = D("2 heroes are needed and I only found {0}.", "hacen falta 2 héroes y solo encuentro {0}.", "il faut 2 héros et je n'en trouve que {0}.", "es werden 2 Helden benötigt, gefunden habe ich nur {0}.", "potrzeba 2 bohaterów, a znaleziono tylko {0}.", "são necessários 2 heróis e só encontrei {0}.", "需要 2 名英雄，但只找到 {0} 名。", "需要 2 名英雄，但只找到 {0} 名。", "servono 2 eroi e ne ho trovati solo {0}.", "영웅 2명이 필요하지만 {0}명만 찾았습니다.", "нужно 2 героя, а найдено только {0}.", "2 hős kell, de csak {0} található.")
		};
		foreach (KeyValuePair<string, Dictionary<string, string>> tABLA_GALERIum in TABLA_GALERIA)
		{
			TABLA[tABLA_GALERIum.Key] = tABLA_GALERIum.Value;
		}
		foreach (KeyValuePair<string, string> cHECO_GALERIum in CHECO_GALERIA)
		{
			CHECO[cHECO_GALERIum.Key] = cHECO_GALERIum.Value;
		}
		foreach (KeyValuePair<string, string> item in CHECO)
		{
			if (TABLA.TryGetValue(item.Key, out var value))
			{
				value["cs"] = item.Value;
			}
		}
		string[] array = TABLA.Keys.Where((string k) => !CHECO.ContainsKey(k)).ToArray();
		if (array.Length != 0)
		{
			Bootstrap.Log("sin traducir al checo: " + string.Join(", ", array));
		}
	}
}
