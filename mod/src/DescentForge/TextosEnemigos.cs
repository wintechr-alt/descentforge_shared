using System.Collections.Generic;

namespace DescentForge;

public static class TextosEnemigos
{
	public static readonly string[] Idiomas = new string[13]
	{
		"en", "es", "fr", "de", "it", "pt", "pl", "hu", "zh-cn", "cs",
		"ko", "ru", "zh-tw"
	};

	public static readonly Dictionary<string, string[]> Textos = new Dictionary<string, string[]>
	{
		["A2Q01_DEFEND_VRASKHAR"] = new string[13]
		{
			"After this attack, the enemy <style=Term><link=TERM_SHIFT>Shifts</link></style> 1 space towards the highlighted space unless you <style=Term><link=TERM_STRESSED>stress</link></style> 1 card.", "Después de este ataque, el enemigo realiza <style=Term><link=TERM_SHIFT>Desplazamiento</link></style> 1 casilla hacia la casilla indicada a menos que <style=Term><link=TERM_STRESSED>estreses</link></style> 1 carta.", "Après cette attaque, l'Ennemi <style=Term><link=TERM_SHIFT>Glisse</link></style> de 1 vers la case en surbrillance, à moins de <style=Term><link=TERM_STRESSED>stresser</link></style> 1 carte.", "Nach diesem Angriff: Der Gegner macht 1 <style=Term><link=TERM_SHIFT>Schritt</link></style> auf das hervorgehobene Feld zu, es sei denn, du <style=Term><link=TERM_STRESSED>belastest</link></style> 1 Karte.", "Dopo questo attacco, il nemico <style=Term><link=TERM_SHIFT>scatta</link></style> 1 verso la casella evidenziata a meno che tu non <style=Term><link=TERM_STRESSED>spossi</link></style> 1 carta.", "Após este ataque, o inimigo se <style=Term><link=TERM_SHIFT>Desloca</link></style>1 espaço em direção ao espaço destacado, a menos que você <style=Term><link=TERM_STRESSED>estresse</link></style> 1 carta.", "Gdy zakończysz ten atak, wróg wykonuje <style=Term><link=TERM_SHIFT>przemieszczenie</link></style> 1 w kierunku podświetlonego pola, chyba że położysz żeton <style=Term><link=TERM_STRESSED>stresu</link></style> na 1 karcie.", "After this attack, the enemy <style=Term><link=TERM_SHIFT>Shifts</link></style> 1 space towards the highlighted space unless you <style=Term><link=TERM_STRESSED>stress</link></style> 1 card.", "这次攻击后，敌人朝着高亮格子<style=Term><link=TERM_SHIFT>移形</link></style>1格，除非你<style=Term><link=TERM_STRESSED>重压</link></style>1张卡牌。", "After this attack, the enemy <style=Term><link=TERM_SHIFT>Shifts</link></style> 1 space towards the highlighted space unless you <style=Term><link=TERM_STRESSED>stress</link></style> 1 card.",
			"After this attack, the enemy <style=Term><link=TERM_SHIFT>Shifts</link></style> 1 space towards the highlighted space unless you <style=Term><link=TERM_STRESSED>stress</link></style> 1 card.", "После этой атаки, если вы не <style=Term><link=TERM_STRESSED>напряжёте</link></style> 1 карту, враг совершает <style=Term><link=TERM_SHIFT>шаг</link></style> 1 в сторону подсвеченной клетки.", "本次攻擊後，該敵人向突出顯示格 <b><style=Term><link=TERM_SHIFT>瞬步</link></style></b>1格，除非你<style=Term><link=TERM_STRESSED>施壓</link></style>1張卡牌。"
		},
		["A2Q01_ENEMY_VRASKHAR"] = new string[13]
		{
			"Uthuk Thief", "Ladrona Uthuk", "voleuse uthuk", "Uthuk-Diebin", "Ladra Uthuk", "Ladra Uthuk", "Złodziejka Uthuków", "Uthuk Thief", "乌苏克窃贼", "Uthuk Thief",
			"Uthuk Thief", "Утхукская воровка", "烏圖克盜賊"
		},
		["A2Q06_DELPHYNDRAS_MISTAKE"] = new string[13]
		{
			"Delphyndra's Mistake", "El error de Delphyndra", "L'Erreur de Delphyndra", "Delphyndras Fehler", "Errore di Delphyndra", "O Erro de Delphyndra", "Błąd Delphyndry", "Delphyndra's Mistake", "德尔芬德拉的疏忽", "Delphyndra's Mistake",
			"Delphyndra's Mistake", "Ошибка Дельфиндры", "德爾芬德拉的錯誤"
		},
		["A2Q06_DELPHYNDRAS_MISTAKE_DEFEND"] = new string[13]
		{
			"<b>Unrelenting:</b> This enemy is immune to <style=Term><link=TERM_ENFEEBLED>enfeebled</link></style>. If your attack has fewer than 4 <style=Term><link=TERM_SUCCESS>\uf5e8</link></style>, <style=Term><link=TERM_TERRIFIED>terrify</link></style> a card.", "<b>Implacable:</b> Este enemigo es inmune a <style=Term><link=TERM_ENFEEBLED>debilitado</link></style>. Si tu ataque tiene menos de 4 <style=Term><link=TERM_SUCCESS>\uf5e8</link></style>, <style=Term><link=TERM_TERRIFIED>aterroriza</link></style> una carta.", "<b>Implacable\u00a0:</b> cet Ennemi est immunisé contre le statut <style=Term><link=TERM_ENFEEBLED>affaibli</link></style>. Si votre attaque a moins de 4 <style=Term><link=TERM_SUCCESS>\uf5e8</link></style>, <style=Term><link=TERM_TERRIFIED>terrifiez</link></style> une carte.", "<b>UNERBITTLICH.</b> Dieser Gegner ist immun gegen <style=Term><link=TERM_ENFEEBLED>Entkräften</link></style>. Falls dein Angriff weniger als 4 <style=Term><link=TERM_SUCCESS>\uf5e8</link></style> erzielt, <style=Term><link=TERM_TERRIFIED>verängstige</link></style> 1 Karte.", "<b>Implacabile:</b> Questo nemico è immune a <style=Term><link=TERM_ENFEEBLED>indebolimento</link></style>. Se il tuo attacco ha 3 o meno <style=Term><link=TERM_SUCCESS>\uf5e8</link></style>, <style=Term><link=TERM_TERRIFIED> terrorizza</link></style> 1 carta.", "<b>Implacável:</b> Este inimigo é imune a ficar <style=Term><link=TERM_ENFEEBLED>febril</link></style>. Se o seu ataque tiver menos de 4 <style=Term><link=TERM_SUCCESS>\uf5e8</link></style>, <style=Term><link=TERM_TERRIFIED>aterrorize</link></style> uma carta.", "<b>Nieubłagany.</b> Ten wróg ma niewrażliwość na <style=Term><link=TERM_ENFEEBLED>wycieńczenie</link></style>. Jeśli podczas ataku uzyskałeś mniej niż 4 <style=Term><link=TERM_SUCCESS>\uf5e8</link></style>, połóż żeton <style=Term><link=TERM_TERRIFIED>przerażenia</link></style> na 1 karcie.", "<b>Unrelenting:</b> This enemy is immune to <style=Term><link=TERM_ENFEEBLED>enfeebled</link></style>. If your attack has fewer than 4 <style=Term><link=TERM_SUCCESS>\uf5e8</link></style>, <style=Term><link=TERM_TERRIFIED>terrify</link></style> a card.", "<b>无情：</b>本敌人免疫<style=Term><link=TERM_ENFEEBLED>孱弱</link></style>。如果你的攻击少于4<style=Term><link=TERM_SUCCESS>\uf5e8</link></style>，<style=Term><link=TERM_TERRIFIED>惊惧</link></style>1张卡牌。", "<b>Unrelenting:</b> This enemy is immune to <style=Term><link=TERM_ENFEEBLED>enfeebled</link></style>. If your attack has fewer than 4 <style=Term><link=TERM_SUCCESS>\uf5e8</link></style>, <style=Term><link=TERM_TERRIFIED>terrify</link></style> a card.",
			"<b>Unrelenting:</b> This enemy is immune to <style=Term><link=TERM_ENFEEBLED>enfeebled</link></style>. If your attack has fewer than 4 <style=Term><link=TERM_SUCCESS>\uf5e8</link></style>, <style=Term><link=TERM_TERRIFIED>terrify</link></style> a card.", "<b>Неумолимый:</b> Этот враг невосприимчив к <style=Term><link=TERM_ENFEEBLED>ослаблению</link></style>. Если у вашей атаки менее 4 <style=Term><link=TERM_SUCCESS>\uf5e8</link></style>, <style=Term><link=TERM_TERRIFIED>испугайте</link></style> 1 карту.", "<b>不屈：</b> 這個敵人免疫<style=Term><link=TERM_ENFEEBLED>弱化</link></style>。如果你的攻擊少於4<style=Term><link=TERM_SUCCESS>\uf5e8</link></style>，<style=Term><link=TERM_TERRIFIED>震懾</link></style>1張卡牌。"
		},
		["ENEMY_DEFEND_DOOMCALLER"] = new string[13]
		{
			"<b>Toll for Thee:</b> Your enmity is increased...?", "<b>Toll for Thee:</b> Your enmity is increased...?", "<b>Toll for Thee:</b> Your enmity is increased...?", "<b>Toll for Thee:</b> Your enmity is increased...?", "<b>Toll for Thee:</b> Your enmity is increased...?", "<b>Toll for Thee:</b> Your enmity is increased...?", "<b>Toll for Thee:</b> Your enmity is increased...?", "<b>Toll for Thee:</b> Your enmity is increased...?", "<b>Toll for Thee:</b> Your enmity is increased...?", "<b>Toll for Thee:</b> Your enmity is increased...?",
			"<b>Toll for Thee:</b> Your enmity is increased...?", "<b>Toll for Thee:</b> Your enmity is increased...?", "<b>Toll for Thee:</b> Your enmity is increased...?"
		},
		["ENEMY_DEFEND_EVIL_VAERIX"] = new string[13]
		{
			"Another enemy's defense is increased by 1.", "La defensa de otro enemigo ha aumentado en 1.", "<i>La défense d’un autre Ennemi augmente de 1.</i>", "Die Verteidigung eines weiteren Gegners wurde um 1 erhöht.", "La difesa di un altro nemico aumenta di 1.", "<i>A defesa de outro inimigo aumentou em 1.</i>", "Obrona innego wroga została zwiększona o 1.", "Egy másik ellenség védelme megnőtt 1-gyel.", "另一个敌人的防御已经增加了1。", "Another enemy's defense is increased by 1.",
			"또 다른 적 하나의 방어가 1만큼 증가합니다.", "Защита другого врага увеличивается на 1.", "<i>另一個敵人的防禦已經增加了1。</i>"
		},
		["ENEMY_DEFEND_FIREBREATHER"] = new string[13]
		{
			"<b>Flame-thickened Scale:</b> The Firebreather is immune to <style=Term><link=TERM_AFFLICTED>affliction</link></style>. After this attack, if you spent 3 or fewer <style=Term><link=TERM_SUCCESS>\uf5e8</link></style>, <style=Term><link=TERM_SCARRED>scar</link></style> 1 card.", "<b>Escamas reforzadas por el fuego:</b> El escupefuego es inmune a la <style=Term><link=TERM_AFFLICTED>aflicción</link></style>. Después de este ataque, si gastaste 3 o menos <style=Term><link=TERM_SUCCESS>\uf5e8</link></style>, <style=Term><link=TERM_SCARRED>cicatriza</link></style> 1 carta.", "<b>Écaille renforcée\u00a0: </b> le crachefeu est immunisé contre le statut <style=Term><link=TERM_AFFLICTED>accablé</link></style>. Après cette attaque, si vous dépensez 3 <style=Term><link=TERM_SUCCESS>\uf5e8</link></style> ou moins, <style=Term><link=TERM_SCARRED>balafrez</link></style> 1 carte.", "<b>FLAMMENGEHÄRTETE SCHUPPEN.</b> Der Feuerspeier ist immun gegen <style=Term><link=TERM_AFFLICTED>zermürben</link></style>. Nach diesem Angriff: Falls du 3 oder weniger <style=Term><link=TERM_SUCCESS>\uf5e8</link></style> ausgegeben hast, <style=Term><link=TERM_SCARRED>brandmarke</link></style> 1 Karte.", "<b>Scaglie Temprate:</b> Il nemico è immune allo status <style=Term><link=TERM_AFFLICTED>afflitto</link></style>. Dopo il tuo attacco, se hai speso 3 o meno <style=Term><link=TERM_SUCCESS>\uf5e8</link></style>, <style=Term><link=TERM_SCARRED>sfregia</link></style> 1 carta.", "<b>Escamas Flamejantes:</b> o Soprador de Chamas não pode ficar <style=Term><link=TERM_AFFLICTED>atormentado</link></style>. Após este ataque, se você gastar 3 ou menos <style=Term><link=TERM_SUCCESS>\uf5e8</link></style>, <style=Term><link=TERM_SCARRED>marque</link></style> 1 carta.", "<b>Łuska wzmocniona ogniem</b>: Ogniomiot jest odporny na <style=Term><link=TERM_AFFLICTED>cierpienie</link></style>. Po wykonaniu tego ataku połóż żeton <style=Term><link=TERM_SCARRED>blizny</link></style> na 1 karcie, jeśli zużyłeś 3 albo mniej <style=Term><link=TERM_SUCCESS>\uf5e8</link></style>.", "<b>Tűzben edzett pikkelyek:</b> A Tűzokádó immunis a <style=Term><link=TERM_AFFLICTED>megsebesülésre</link></style>. E támadás után, ha 3 vagy kevesebb <style=Term><link=TERM_SUCCESS>\uf5e8</link></style>-t költöttél, akkor <style=Term><link=TERM_SCARRED>vágj meg</link></style> 1 kártyát.", "<b>烈焰厚鳞：</b>火焰吐息者免疫<style=Term><link=TERM_AFFLICTED>苦痛</link></style>.这次攻击后，如果你花费了最多3<style=Term><link=TERM_SUCCESS>\uf5e8</link></style>，<style=Term><link=TERM_SCARRED>伤痕</link></style>1张卡牌。", "<b>Flame-thickened Scale:</b> The Firebreather is immune to <style=Term><link=TERM_AFFLICTED>affliction</link></style>. After this attack, if you spent 3 or fewer <style=Term><link=TERM_SUCCESS>\uf5e8</link></style>, <style=Term><link=TERM_SCARRED>scar</link></style> 1 card.",
			"<b>화염 비늘:</b> 화염 숨결은 <style=Term><link=TERM_AFFLICTED>고통</link></style>에 면역입니다. 이 공격 후, 3개 이하의 <style=Term><link=TERM_SUCCESS>\uf5e8</link></style>을 소비하면, 카드 1장에 <style=Term><link=TERM_SCARRED>상처</link></style>를 올립니다.", "<b>Укреплённая пламенем чешуя:</b> Огнедышащий невосприимчив к <style=Term><link=TERM_AFFLICTED>сокрушению</link></style>. После этой атаки, если вы потратили 3 или меньше <style=Term><link=TERM_SUCCESS>\uf5e8</link></style>, <style=Term><link=TERM_SCARRED>травмируйте</link></style> 1 карту.", "<b>烈焰厚鱗：</b>火焰吐息者免疫<style=Term><link=TERM_AFFLICTED>創傷</link></style>.這次攻擊後，如果你花費了最多3<style=Term><link=TERM_SUCCESS>\uf5e8</link></style>，<style=Term><link=TERM_SCARRED>負傷</link></style>1張卡牌。"
		},
		["ENEMY_DEFEND_MERCENARY"] = new string[13]
		{
			"<b>Duelist:</b> This enemy will target the last hero who attacked them this round.", "<b>Duelist:</b> This enemy will target the last hero who attacked them this round.", "<b>Duelist:</b> This enemy will target the last hero who attacked them this round.", "<b>Duelist:</b> This enemy will target the last hero who attacked them this round.", "<b>Duelist:</b> This enemy will target the last hero who attacked them this round.", "<b>Duelist:</b> This enemy will target the last hero who attacked them this round.", "<b>Duelist:</b> This enemy will target the last hero who attacked them this round.", "<b>Duelist:</b> This enemy will target the last hero who attacked them this round.", "<b>Duelist:</b> This enemy will target the last hero who attacked them this round.", "<b>Duelist:</b> This enemy will target the last hero who attacked them this round.",
			"<b>Duelist:</b> This enemy will target the last hero who attacked them this round.", "<b>Duelist:</b> This enemy will target the last hero who attacked them this round.", "<b>Duelist:</b> This enemy will target the last hero who attacked them this round."
		},
		["ENEMY_DEFEND_MISTWITCH"] = new string[13]
		{
			"<b>Creeping Poison:</b> The Viper Legion Witch is immune to <style=Term><link=TERM_ENFEEBLED>enfeebled</link></style>. During this attack, when a hero within 3 spaces places 1 or more <style=Term><link=TERM_FATIGUE>\uf5e3</link></style> on a card, infect that card.", "<b>Veneno insidioso:</b> La bruja de la legión viperina es inmune a <style=Term><link=TERM_ENFEEBLED>debilitado</link></style>. Durante esta defensa, cuando un héroe que esté a 3 o menos casillas coloque 1 o más <style=Term><link=TERM_FATIGUE>\uf5e3</link></style> sobre una carta, infecta esa carta.", "<b>Poison insidieux\u00a0: </b> le sorcier de la Légion vipère est immunisé contre le statut <style=Term><link=TERM_ENFEEBLED>affaibli</link></style>. Pendant cette défense, lorsqu’un Héros situé dans un rayon de 3 cases assigne au moins 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style> à une carte, il <style=Term><link=TERM_INFECTED>infecte</link></style> également cette carte.", "<b>SCHLEICHENDES GIFT.</b> Die Schlangenhexe ist immun gegen <style=Term><link=TERM_ENFEEBLED>entkräften</link></style>. Während dieser Verteidigung: Sobald ein Held innerhalb von 3 Feldern 1 oder mehrere <style=Term><link=TERM_FATIGUE>\uf5e3</link></style> auf eine Karte platziert, infiziere die Karte.", "<b>Veleno Strisciante:</b> Il nemico è immune allo status <style=Term><link=TERM_ENFEEBLED>indebolito</link></style>. Durante la sua difesa, quando un eroe entro 3 caselle colloca 1 o più <style=Term><link=TERM_FATIGUE>\uf5e3</link></style> su una carta, infetta quella carta.", "<b>Veneno Rastejante:</b> a Bruxa da Legião Víbora não pode ficar <style=Term><link=TERM_ENFEEBLED>febril</link></style>. Durante esta defesa, quando um herói em até 3 espaços de distância coloca 1 ou mais <style=Term><link=TERM_FATIGUE>\uf5e3</link></style> em uma carta, infecte tal carta.", "<b>Pełzająca trucizna</b>: Wiedźma Żmijowego Legionu jest odporna na <style=Term><link=TERM_ENFEEBLED>wycieńczenie</link></style>. W trakcie tego ataku, jeśli bohater znajdujący się w zasięgu do 3 pól położy na karcie co najmniej 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style>, kładzie na tej samej karcie żeton <style=Term><link=TERM_INFECTED>zakażenia</link></style>.", "<b>Lopakodó méreg:</b> A Viperalégió-boszorkány immunis a <style=Term><link=TERM_ENFEEBLED>legyengülésre</link></style>. A védekezés során, ha egy hős 3 mező távolságon belül ráhelyez legalább 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style>-ot egy kártyára, akkor az a kártya <style=Term><link=TERM_INFECTED>fertőzötté</link></style> válik.", "<b>蔓延剧毒：</b>蝰蛇军团女巫免疫<style=Term><link=TERM_ENFEEBLED>孱弱</link></style>。这次防御期间，一位3格内的英雄在一张卡牌上放置<style=Term><link=TERM_FATIGUE>\uf5e3</link></style>时，感染该卡牌。", "<b>Creeping Poison:</b> The Viper Legion Witch is immune to <style=Term><link=TERM_ENFEEBLED>enfeebled</link></style>. During this attack, when a hero within 3 spaces places 1 or more <style=Term><link=TERM_FATIGUE>\uf5e3</link></style> on a card, infect that card.",
			"<b>피어오르는 독안개:</b> 독사 군단 마녀는 <style=Term><link=TERM_ENFEEBLED>약화</link></style>에 면역입니다. 이번 방어 동안, 3칸 이내에 있는 영웅이 1개 이상의 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style>를 카드에 올리면, 그 카드에 오염을 올립니다.", "<b>Ползучий яд:</b> ведьма Змеиного легиона невосприимчива к <style=Term><link=TERM_ENFEEBLED>ослаблению</link></style>. Во время защиты, когда герой в пределах 3 клеток кладёт на карту 1 или больше <style=Term><link=TERM_FATIGUE>\uf5e3</link></style>, отравите эту карту.", "<b>蔓延劇毒：</b>蝰蛇軍團女巫免疫<style=Term><link=TERM_ENFEEBLED>弱化</link></style>。這次防禦中，一位3格內的英雄在一張卡牌上放置<style=Term><link=TERM_FATIGUE>\uf5e3</link></style>時，感染該卡牌。"
		},
		["ENEMY_DEFEND_MORANT"] = new string[13]
		{
			"Morant cannot be attacked while another enemy is within 2 spaces of him.", "Morant no puede ser atacado mientras haya otro enemigo a 2 o menos casillas de él.", "Morant ne peut pas être attaqué tant qu'un autre Ennemi se trouve dans un rayon de 2 cases de lui.", "Morant kann nicht angegriffen werden, solange ein anderer Gegner innerhalb von 2 Feldern zu ihm ist.", "Morant non può essere attaccato mentre un altro nemico si trova entro 2 caselle da lui.", "Morant não pode ser atacado enquanto outro inimigo estiver a até 2 espaços dele.", "Moranta nie można zaatakować, jeśli w zasięgu do 2 pól od niego jest inny wróg.", "Morant cannot be attacked while another enemy is within 2 spaces of him.", "有其他敌人位于莫兰特2格内时，莫兰特不能被攻击。", "Morant cannot be attacked while another enemy is within 2 spaces of him.",
			"Morant cannot be attacked while another enemy is within 2 spaces of him.", "Морант не может быть атакован, пока в пределах 2 клеток от него есть другой враг.", "<i>當距離莫蘭特2格範圍內有其他敵人時，莫蘭特無法被攻擊。</i>"
		},
		["ENEMY_DEFEND_Q11_OP"] = new string[13]
		{
			"<b>Dirty Fighting</b>: After this attack, <style=Term><link=TERM_INFECTED>infect</link></style> 1 card.", "<b>Pelea sucia</b>: Después de este ataque, <style=Term><link=TERM_INFECTED>infecta</link></style> 1 carta.", "<b>Combat déloyal\u00a0:</b> après cette attaque, <style=Term><link=TERM_INFECTED>infectez</link></style> 1 carte.", "<b>SCHMUTZIGE TRICKS.</b> Nach diesem Angriff: <style=Term><link=TERM_INFECTED>Infiziere</link></style> 1 Karte.", "<b>Combattimento Sleale:</b> Dopo il tuo attacco, <style=Term><link=TERM_INFECTED>infetta</link></style> 1 carta.", "<b>Luta Suja</b>: após este ataque, <style=Term><link=TERM_INFECTED>infecte</link></style> 1 carta.", "<b>Nieczysta walka</b>: Po tym ataku połóż żeton <style=Term><link=TERM_INFECTED>zakażenia</link></style> na 1 karcie.", "<b>Piszkos trükkök</b>: E támadás után <style=Term><link=TERM_INFECTED>fertőzz meg</link></style> 1 kártyát.", "<b>肮脏手段</b>：这次攻击后，<style=Term><link=TERM_INFECTED>感染</link></style>1张卡牌。", "<b>Dirty Fighting</b>: After this attack, <style=Term><link=TERM_INFECTED>infect</link></style> 1 card.",
			"<b>비열함</b>: 이 공격 후, 카드 1장에 <style=Term><link=TERM_INFECTED>오염</link></style>을 올립니다.", "<b>Грязный бой</b>: после этой атаки <style=Term><link=TERM_INFECTED>отравите</link></style> 1 карту.", "<b>骯髒手段</b>：這次攻擊後，<style=Term><link=TERM_INFECTED>感染</link></style>1張卡牌。"
		},
		["ENEMY_DEFEND_Q4_VAGABOND"] = new string[13]
		{
			"<b>Demonic Guidance:</b> After you attack, this enemy <style=Term><link=TERM_SHIFT>shifts</link></style> 1 toward you.", "<b>Guía demoníaca:</b> Después de que ataques, este enemigo realiza <style=Term><link=TERM_SHIFT>Desplazamiento</link></style> 1 hacia ti.", "<b>Guide démoniaque\u00a0:</b> après votre attaque, cet Ennemi <b><style=Term><link=TERM_SHIFT>Glisse</link></style> de 1</b> vers vous.", "<b>DÄMONISCHE FÜHRUNG.</b> Nach diesem Angriff: Dieser Gegner macht 1 <style=Term><link=TERM_SHIFT>Schritt</link></style> auf dich zu.", "<b>Guida Demoniaca:</b> Dopo il tuo attacco, il nemico <style=Term><link=TERM_SHIFT>scatta</link></style> 1 verso di te.", "<b>Orientação Demoníaca:</b> Depois que você ataca, este inimigo <style=Term><link=TERM_SHIFT>desloca</link></style> 1 em direção a você.", "<b>Demoniczny przewodnik:</b> Gdy zakończysz ten atak, ten wróg wykonuje <style=Term><link=TERM_SHIFT>przemieszczenie</link></style> 1 w twoim kierunku.", "<b>Démoni útmutatás:</b> Miután ez az ellenség támadott, <style=Term><link=TERM_SHIFT>elmozdul</link></style> 1-egy feléd.", "<b>恶魔的指引：</b>在你攻击后，该敌人朝着你<style=Term><link=TERM_SHIFT>移形</link></style>1。", "<b>Demonic Guidance:</b> After you attack, this enemy <style=Term><link=TERM_SHIFT>shifts</link></style> 1 toward you.",
			"<b>악마의 유도:</b> 당신이 공격한 후, 이 적은 당신을 향해 1칸 <style=Term><link=TERM_SHIFT>기동</link></style>합니다.", "<b>Демоническое наставление:</b> после вашей атаки этот враг совершает <style=Term><link=TERM_SHIFT>шаг</link></style> 1 в вашу сторону.", "<b>惡魔的指引：</b> 在你攻擊後，該敵人朝著你<style=Term><link=TERM_SHIFT>瞬步</link></style>1。"
		},
		["ENEMY_DEFEND_REANIMATE"] = new string[13]
		{
			"<b>Overlapping Defense:</b> After the attack, another Reanimate shifts 1 toward this enemy.", "<b>Overlapping Defense:</b> After the attack, another Reanimate shifts 1 toward this enemy.", "<b>Overlapping Defense:</b> After the attack, another Reanimate shifts 1 toward this enemy.", "<b>Overlapping Defense:</b> After the attack, another Reanimate shifts 1 toward this enemy.", "<b>Overlapping Defense:</b> After the attack, another Reanimate shifts 1 toward this enemy.", "<b>Overlapping Defense:</b> After the attack, another Reanimate shifts 1 toward this enemy.", "<b>Overlapping Defense:</b> After the attack, another Reanimate shifts 1 toward this enemy.", "<b>Overlapping Defense:</b> After the attack, another Reanimate shifts 1 toward this enemy.", "<b>Overlapping Defense:</b> After the attack, another Reanimate shifts 1 toward this enemy.", "<b>Overlapping Defense:</b> After the attack, another Reanimate shifts 1 toward this enemy.",
			"<b>Overlapping Defense:</b> After the attack, another Reanimate shifts 1 toward this enemy.", "<b>Overlapping Defense:</b> After the attack, another Reanimate shifts 1 toward this enemy.", "<b>Overlapping Defense:</b> After the attack, another Reanimate shifts 1 toward this enemy."
		},
		["ENEMY_DEFEND_SALAMANDER"] = new string[13]
		{
			"<b>Hardened Scales:</b> During this attack, if this enemy is not weak to one of your weapon's damage types, its defense increases by 2.", "<b>Hardened Scales:</b> During this attack, if this enemy is not weak to one of your weapon's damage types, its defense increases by 2.", "<b>Hardened Scales:</b> During this attack, if this enemy is not weak to one of your weapon's damage types, its defense increases by 2.", "<b>Hardened Scales:</b> During this attack, if this enemy is not weak to one of your weapon's damage types, its defense increases by 2.", "<b>Hardened Scales:</b> During this attack, if this enemy is not weak to one of your weapon's damage types, its defense increases by 2.", "<b>Hardened Scales:</b> During this attack, if this enemy is not weak to one of your weapon's damage types, its defense increases by 2.", "<b>Hardened Scales:</b> During this attack, if this enemy is not weak to one of your weapon's damage types, its defense increases by 2.", "<b>Hardened Scales:</b> During this attack, if this enemy is not weak to one of your weapon's damage types, its defense increases by 2.", "<b>Hardened Scales:</b> During this attack, if this enemy is not weak to one of your weapon's damage types, its defense increases by 2.", "<b>Hardened Scales:</b> During this attack, if this enemy is not weak to one of your weapon's damage types, its defense increases by 2.",
			"<b>Hardened Scales:</b> During this attack, if this enemy is not weak to one of your weapon's damage types, its defense increases by 2.", "<b>Hardened Scales:</b> During this attack, if this enemy is not weak to one of your weapon's damage types, its defense increases by 2.", "<b>Hardened Scales:</b> During this attack, if this enemy is not weak to one of your weapon's damage types, its defense increases by 2."
		},
		["ENEMY_DEFEND_THE_BAILIFF"] = new string[13]
		{
			"<b>Long arm of the law:</b> After this attack, the target moves 1 space toward Bailiff Gorzae.", "<b>El largo brazo de la ley:</b> Después de este ataque, el objetivo se mueve 1 casilla hacia la alguacil Gorzae.", "<b>La suprématie de la loi\u00a0:</b> après cette attaque, la cible se déplace de 1 case vers l'huissière Gorzae.", "<b>DER LANGE ARM DES GESETZES.</b> Nach diesem Angriff: Das Ziel bewegt sich um 1 Feld auf Gerichtsdienerin Gorzae zu.", "<b>Il lungo braccio della legge:</b> Dopo questo attacco, il bersaglio si muove di 1 casella verso l'ufficiale giudiziaria Gorzae.", "<b>Braço longo da lei:</b> Após este ataque, o alvo se move 1 espaço em direção à Oficial de Justiça Gorzae.", "<b>Długie ramię sprawiedliwości:</b> Po rozpatrzeniu tego ataku rusz się o 1 pole w kierunku nadzorczyni Gorzae.", "<b>Long arm of the law:</b> After this attack, the target moves 1 space toward Bailiff Gorzae.", "<b>法网恢恢：</b>这次攻击后，目标朝着法警戈泽尔移动1格。", "<b>Long arm of the law:</b> After this attack, the target moves 1 space toward Bailiff Gorzae.",
			"<b>Long arm of the law:</b> After this attack, the target moves 1 space toward Bailiff Gorzae.", "<b>Карающая рука закона:</b> после этой атаки цель перемещается на 1 клетку в сторону пристава Горзэ.", "<b>法網恢恢：</b> 本次攻擊後，朝法警歌札爾移動1格。"
		},
		["ENEMY_DEFEND_VAMPIRE"] = new string[13]
		{
			"<b>Vampiric Reflexes:</b> This enemy has increased defense and is immune to enfeebled and slowed. After the attack, this enemy's defense is reduced by 1 until the end of the round.", "<b>Vampiric Reflexes:</b> This enemy has increased defense and is immune to enfeebled and slowed. After the attack, this enemy's defense is reduced by 1 until the end of the round.", "<b>Vampiric Reflexes:</b> This enemy has increased defense and is immune to enfeebled and slowed. After the attack, this enemy's defense is reduced by 1 until the end of the round.", "<b>Vampiric Reflexes:</b> This enemy has increased defense and is immune to enfeebled and slowed. After the attack, this enemy's defense is reduced by 1 until the end of the round.", "<b>Vampiric Reflexes:</b> This enemy has increased defense and is immune to enfeebled and slowed. After the attack, this enemy's defense is reduced by 1 until the end of the round.", "<b>Vampiric Reflexes:</b> This enemy has increased defense and is immune to enfeebled and slowed. After the attack, this enemy's defense is reduced by 1 until the end of the round.", "<b>Vampiric Reflexes:</b> This enemy has increased defense and is immune to enfeebled and slowed. After the attack, this enemy's defense is reduced by 1 until the end of the round.", "<b>Vampiric Reflexes:</b> This enemy has increased defense and is immune to enfeebled and slowed. After the attack, this enemy's defense is reduced by 1 until the end of the round.", "<b>Vampiric Reflexes:</b> This enemy has increased defense and is immune to enfeebled and slowed. After the attack, this enemy's defense is reduced by 1 until the end of the round.", "<b>Vampiric Reflexes:</b> This enemy has increased defense and is immune to enfeebled and slowed. After the attack, this enemy's defense is reduced by 1 until the end of the round.",
			"<b>Vampiric Reflexes:</b> This enemy has increased defense and is immune to enfeebled and slowed. After the attack, this enemy's defense is reduced by 1 until the end of the round.", "<b>Vampiric Reflexes:</b> This enemy has increased defense and is immune to enfeebled and slowed. After the attack, this enemy's defense is reduced by 1 until the end of the round.", "<b>Vampiric Reflexes:</b> This enemy has increased defense and is immune to enfeebled and slowed. After the attack, this enemy's defense is reduced by 1 until the end of the round."
		},
		["ENEMY_DEFEND_VIPER"] = new string[13]
		{
			"<b>Countershot:</b> After this attack, if you did not roll a [SUR], suffer 1 [DAM].", "<b>Countershot:</b> After this attack, if you did not roll a [SUR], suffer 1 [DAM].", "<b>Countershot:</b> After this attack, if you did not roll a [SUR], suffer 1 [DAM].", "<b>Countershot:</b> After this attack, if you did not roll a [SUR], suffer 1 [DAM].", "<b>Countershot:</b> After this attack, if you did not roll a [SUR], suffer 1 [DAM].", "<b>Countershot:</b> After this attack, if you did not roll a [SUR], suffer 1 [DAM].", "<b>Countershot:</b> After this attack, if you did not roll a [SUR], suffer 1 [DAM].", "<b>Countershot:</b> After this attack, if you did not roll a [SUR], suffer 1 [DAM].", "<b>Countershot:</b> After this attack, if you did not roll a [SUR], suffer 1 [DAM].", "<b>Countershot:</b> After this attack, if you did not roll a [SUR], suffer 1 [DAM].",
			"<b>Countershot:</b> After this attack, if you did not roll a [SUR], suffer 1 [DAM].", "<b>Countershot:</b> After this attack, if you did not roll a [SUR], suffer 1 [DAM].", "<b>Countershot:</b> After this attack, if you did not roll a [SUR], suffer 1 [DAM]."
		},
		["ENEMY_DEFEND_WING_LIEUTENANT_DRYS"] = new string[13]
		{
			"<b>Wing Lieutenant:</b> After this attack, Lieutenant Drys <style=Term><link=TERM_SHIFT>shifts</link></style> 1 away from you. The nearest other enemy <style=Term><link=TERM_SHIFT>shifts</link></style> 1 toward you.", "<b>Teniente de ala:</b> Después de este ataque, el teniente Drys realiza <style=Term><link=TERM_SHIFT>Desplazamiento</link></style> 1 alejándose de ti. El enemigo más cercano distinto a él realiza <style=Term><link=TERM_SHIFT>Desplazamiento</link></style> 1 hacia ti.", "<b>Officier d’escadron\u00a0:</b> après cette attaque, le lieutenant Drys <b><style=Term><link=TERM_SHIFT>Glisse</link></style> de 1</b> à l’écart de vous. L’autre Ennemi le plus proche <b><style=Term><link=TERM_SHIFT>Glisse</link></style> de 1</b> vers vous.", "<b>GESCHWADERLEUTNANT.</b> Nach diesem Angriff: Leutnant Drys macht 1 <style=Term><link=TERM_SHIFT>Schritt</link></style> von dir weg. Der nächste andere Gegner macht 1 <style=Term><link=TERM_SHIFT>Schritt</link></style> auf dich zu.", "<b>Tenente d'Ala:</b> Dopo il tuo attacco, il nemico Tenente Drys <style=Term><link=TERM_SHIFT>scatta</link></style> 1 allontanandosi da te. Un altro nemico più vicino <style=Term><link=TERM_SHIFT>scatta</link></style> 1 verso di te.", "<b>Tenente Alado:</b> após este ataque, o Tenente Drys <style=Term><link=TERM_SHIFT>desloca</link></style> 1 se afastando de você. O outro inimigo mais próximo <style=Term><link=TERM_SHIFT>desloca</link></style> 1 na sua direção.", "<b>Porucznik:</b> Gdy zakończysz atak na tego wroga, porucznik Drys wykonuje <style=Term><link=TERM_SHIFT>przemieszczenie</link></style> 1, odsuwając się od ciebie. Najbliższy wróg wykonuje <style=Term><link=TERM_SHIFT>przemieszczenie</link></style> 1 w twoim kierunku.", "<b>Szárnyvezető hadnagy</b> E támadás után Drys hadnagy <style=Term><link=TERM_SHIFT>elmozdul</link></style> 1 mezővel távolabbra tőled. A legközelebbi, tőle eltérő ellenség <style=Term><link=TERM_SHIFT>elmozdul</link></style> 1 mezővel közelebbre hozzád.", "<b>龙翼副官：</b>本次攻击后，副官拽斯朝着远离你的方向<style=Term><link=TERM_SHIFT>移形</link></style>1。最近的一个其他敌人朝着你<style=Term><link=TERM_SHIFT>移形</link></style>1。", "<b>Wing Lieutenant:</b> After this attack, Lieutenant Drys <style=Term><link=TERM_SHIFT>shifts</link></style> 1 away from you. The nearest other enemy <style=Term><link=TERM_SHIFT>shifts</link></style> 1 toward you.",
			"<b>제니스의 부관:</b> 이 공격 후, 부관 드라이즈는 당신에게서 1칸 멀어지게끔 <style=Term><link=TERM_SHIFT>기동</link></style>합니다. 가장 가까운 다른 적이 당신을 향해 1칸 <style=Term><link=TERM_SHIFT>기동</link></style>합니다.", "<b>Лейтенант крыла:</b> после этой атаки лейтенант Драйс совершает <style=Term><link=TERM_SHIFT>шаг</link></style> 1 прочь от вас. Ближайший другой враг совершает <style=Term><link=TERM_SHIFT>шаг</link></style> 1 в вашу сторону.", "<b>龍翼副官：</b>本次攻擊後，副官拽斯朝著遠離你的方向<style=Term><link=TERM_SHIFT>瞬步</link></style>1。最近的一個其他敵人朝著你<style=Term><link=TERM_SHIFT>瞬步</link></style>1。"
		},
		["ENEMY_DEFEND_WING_LIEUTENANT_EIZ"] = new string[13]
		{
			"<b>Wing Lieutenant:</b> After this attack, Lieutenant Eiz <style=Term><link=TERM_SHIFT>shifts</link></style> 1 away from you. The nearest other enemy <style=Term><link=TERM_SHIFT>shifts</link></style> 1 toward you.", "<b>Teniente de ala:</b> Después de este ataque, la teniente Eiz realiza <style=Term><link=TERM_SHIFT>Desplazamiento</link></style> 1 alejándose de ti. El enemigo más cercano distinto a ella realiza <style=Term><link=TERM_SHIFT>Desplazamiento</link></style> 1 hacia ti.", "<b>Officier d’escadron\u00a0:</b> après cette attaque, la lieutenante Eiz <b><style=Term><link=TERM_SHIFT>Glisse</link></style> de 1</b> à l’écart de vous. L’autre Ennemi le plus proche <b><style=Term><link=TERM_SHIFT>Glisse</link></style> de 1</b> vers vous.", "<b>GESCHWADERLEUTNANT.</b> Nach diesem Angriff: Leutnant Eiz macht 1 <style=Term><link=TERM_SHIFT>Schritt</link></style> von dir weg. Der nächste andere Gegner macht 1 <style=Term><link=TERM_SHIFT>Schritt</link></style> auf dich zu.", "<b>Tenente d'Ala:</b> Dopo il tuo attacco, il nemico Tenente Eiz <style=Term><link=TERM_SHIFT>scatta</link></style> 1 allontanandosi da te. Un altro nemico più vicino <style=Term><link=TERM_SHIFT>scatta</link></style> 1 verso di te.", "<b>Tenente Alado:</b> após este ataque, a Tenente Eiz <style=Term><link=TERM_SHIFT>desloca</link></style> 1 se afastando de você. O outro inimigo mais próximo <style=Term><link=TERM_SHIFT>desloca</link></style> 1 na sua direção.", "<b>Porucznik:</b> Gdy zakończysz atak na tego wroga, porucznik Eiz wykonuje <style=Term><link=TERM_SHIFT>przemieszczenie</link></style> 1, odsuwając się od ciebie. Najbliższy wróg wykonuje <style=Term><link=TERM_SHIFT>przemieszczenie</link></style> 1 w twoim kierunku.", "<b>Szárnyvezető hadnagy</b> E támadás után Eiz hadnagy <style=Term><link=TERM_SHIFT>elmozdul</link></style> 1 mezővel távolabbra tőled. A legközelebbi, tőle eltérő ellenség <style=Term><link=TERM_SHIFT>elmozdul</link></style> 1 mezővel közelebbre hozzád.", "<b>龙翼副官：</b>本次攻击后，副官伊兹朝着远离你的方向<style=Term><link=TERM_SHIFT>移形</link></style>1。最近的一个其他敌人朝着你<style=Term><link=TERM_SHIFT>移形</link></style>1。", "<b>Wing Lieutenant:</b> After this attack, Lieutenant Eiz <style=Term><link=TERM_SHIFT>shifts</link></style> 1 away from you. The nearest other enemy <style=Term><link=TERM_SHIFT>shifts</link></style> 1 toward you.",
			"<b>제니스의 부관:</b> 이 공격 후, 부관 아이즈는 당신에게서 1칸 멀어지게끔 <style=Term><link=TERM_SHIFT>기동</link></style>합니다. 가장 가까운 다른 적이 당신을 향해 1칸 <style=Term><link=TERM_SHIFT>기동</link></style>합니다.", "<b>Лейтенант крыла:</b> после этой атаки лейтенант Эйз совершает <style=Term><link=TERM_SHIFT>шаг</link></style> 1 прочь от вас. Ближайший другой враг совершает <style=Term><link=TERM_SHIFT>шаг</link></style> 1 в вашу сторону.", "<b>龍翼副官：</b>本次攻擊後，副官伊茲朝著遠離你的方向<style=Term><link=TERM_SHIFT>瞬步</link></style>1。最近的一個其他敵人朝著你<style=Term><link=TERM_SHIFT>瞬步</link></style>1。"
		},
		["ENEMY_DEFEND_WING_LIEUTENANT_ZERAI"] = new string[13]
		{
			"<b>Wing Lieutenant:</b> After this attack, Lieutenant Zerai <style=Term><link=TERM_SHIFT>shifts</link></style> 1 away from you. The nearest other enemy <style=Term><link=TERM_SHIFT>shifts</link></style> 1 toward you.", "<b>Teniente de ala:</b> Después de este ataque, el teniente Zerai realiza <style=Term><link=TERM_SHIFT>Desplazamiento</link></style> 1 alejándose de ti. El enemigo más cercano distinto a él realiza <style=Term><link=TERM_SHIFT>Desplazamiento</link></style> 1 hacia ti.", "<b>Officier d’escadron\u00a0:</b> après cette attaque, le lieutenant Zerai <b><style=Term><link=TERM_SHIFT>Glisse</link></style> de 1</b> à l’écart de vous. L’autre Ennemi le plus proche <b><style=Term><link=TERM_SHIFT>Glisse</link></style> de 1</b> vers vous.", "<b>GESCHWADERLEUTNANT.</b> Nach diesem Angriff: Leutnant Zerai macht 1 <style=Term><link=TERM_SHIFT>Schritt</link></style> von dir weg. Der nächste andere Gegner macht 1 <style=Term><link=TERM_SHIFT>Schritt</link></style> auf dich zu.", "<b>Tenente d'Ala:</b> Dopo il tuo attacco, il nemico Tenente Zerai <style=Term><link=TERM_SHIFT>scatta</link></style> 1 allontanandosi da te. Un altro nemico più vicino <style=Term><link=TERM_SHIFT>scatta</link></style> 1 verso di te.", "<b>Tenente Alado:</b> após este ataque, o Tenente Zerai <style=Term><link=TERM_SHIFT>desloca</link></style> 1 se afastando de você. O outro inimigo mais próximo <style=Term><link=TERM_SHIFT>desloca</link></style> 1 na sua direção.", "<b>Porucznik:</b> Gdy zakończysz atak na tego wroga, porucznik Zerai wykonuje <style=Term><link=TERM_SHIFT>przemieszczenie</link></style> 1, odsuwając się od ciebie. Najbliższy wróg wykonuje <style=Term><link=TERM_SHIFT>przemieszczenie</link></style> 1 w twoim kierunku.", "<b>Szárnyvezető hadnagy</b> E támadás után Zerai hadnagy <style=Term><link=TERM_SHIFT>elmozdul</link></style> 1 mezővel távolabbra tőled. A legközelebbi, tőle eltérő ellenség <style=Term><link=TERM_SHIFT>elmozdul</link></style> 1 mezővel közelebbre hozzád.", "<b>龙翼副官：</b>本次攻击后，副官泽莱朝着远离你的方向<style=Term><link=TERM_SHIFT>移形</link></style>1。最近的一个其他敌人朝着你<style=Term><link=TERM_SHIFT>移形</link></style>1。", "<b>Wing Lieutenant:</b> After this attack, Lieutenant Zerai <style=Term><link=TERM_SHIFT>shifts</link></style> 1 away from you. The nearest other enemy <style=Term><link=TERM_SHIFT>shifts</link></style> 1 toward you.",
			"<b>제니스의 부관:</b> 이 공격 후, 부관 제라이는 당신에게서 1칸 멀어지게끔 <style=Term><link=TERM_SHIFT>기동</link></style>합니다. 가장 가까운 다른 적이 당신을 향해 1칸 <style=Term><link=TERM_SHIFT>기동</link></style>합니다.", "<b>Лейтенант крыла:</b> после этой атаки лейтенант Зерай совершает <style=Term><link=TERM_SHIFT>шаг</link></style> 1 прочь от вас. Ближайший другой враг совершает <style=Term><link=TERM_SHIFT>шаг</link></style> 1 в вашу сторону.", "<b>龍翼副官：</b>本次攻擊後，副官澤萊朝著遠離你的方向<style=Term><link=TERM_SHIFT>瞬步</link></style>1。最近的一個其他敵人朝著你<style=Term><link=TERM_SHIFT>瞬步</link></style>1。"
		},
		["ENEMY_DOOMCALLER_1_PLUR"] = new string[13]
		{
			"DOOMCALLERS", "DOOMCALLERS", "DOOMCALLERS", "DOOMCALLERS", "DOOMCALLERS", "DOOMCALLERS", "DOOMCALLERS", "DOOMCALLERS", "DOOMCALLERS", "DOOMCALLERS",
			"DOOMCALLERS", "DOOMCALLERS", "DOOMCALLERS"
		},
		["ENEMY_DOOMCALLER_1_SING"] = new string[13]
		{
			"DOOMCALLER", "DOOMCALLER", "DOOMCALLER", "DOOMCALLER", "DOOMCALLER", "DOOMCALLER", "DOOMCALLER", "DOOMCALLER", "DOOMCALLER", "DOOMCALLER",
			"DOOMCALLER", "DOOMCALLER", "DOOMCALLER"
		},
		["ENEMY_EVIL_BRYNN"] = new string[13]
		{
			"Shadow Brynn", "Brynn de sombra", "Brynnombre", "Schatten-Brynn", "Brynn d'Ombra", "Sombra de Brynn", "Cień Brynn", "Árny-Brynn", "暗影布琳", "Shadow Brynn",
			"브린의 그림자", "Тень Бринн", "暗影布琳"
		},
		["ENEMY_EVIL_BRYNN_DEFEND"] = new string[13]
		{
			"After the attack, suffer 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style> for each enemy adjacent to Shadow Brynn.", "Después del ataque, sufre 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style> por cada enemigo adyacente a la Brynn de sombra.", "Après cette attaque, subissez 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style> par Ennemi adjacent à Brynnombre.", "Nach dem Angriff: Erleide 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style> für jeden Gegner, der benachbart zu Schatten-Brynn ist.", "Dopo il tuo attacco, subisci 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style> per ogni nemico adiacente al nemico Brynn d'Ombra.", "Após este ataque, sofra 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style> para cada inimigo adjacente à Sombra de Brynn.", "Po tym ataku przyjmij 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style> za każdego wroga sąsiadującego z Cieniem Brynn.", "A támadás után elszenvedsz 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style>-ot az Árny-Brynn-nel szomszédos minden egyes ellenség után.", "攻击后，每有一个敌人与暗影布琳相邻，承受1<style=Term><link=TERM_FATIGUE>\uf5e3</link></style>。", "After the attack, suffer 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style> for each enemy adjacent to Shadow Brynn.",
			"이 공격 후, 브린의 그림자에 인접한 적 하나당 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style>를 받습니다.", "После этой атаки получите 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style> за каждого врага на соседней с Тенью Бринн клетке.", "這次攻擊後，每有一個敵人與暗影布琳相鄰，承受1<style=Term><link=TERM_FATIGUE>\uf5e3</link></style>。"
		},
		["ENEMY_EVIL_CHANCE"] = new string[13]
		{
			"Shadow Chance", "Venturoso de sombra", "Veinombre", "Schatten-Fortunis", "Sorte d'Ombra", "Sombra de Chance", "Cień Fuksa", "Árny-Sansz", "暗影钱斯", "Shadow Chance",
			"찬스의 그림자", "Тень Шанса", "暗影潛斯"
		},
		["ENEMY_EVIL_GALADEN"] = new string[13]
		{
			"Shadow Galaden", "Galaden de sombra", "Galadombre", "Schatten-Galaden", "Galaden d'Ombra", "Sombra de Galaden", "Cień Galadena", "Árny-Galaden", "暗影加拉登", "Shadow Galaden",
			"갈라덴의 그림자", "Тень Галадена", "暗影葛雷登"
		},
		["ENEMY_EVIL_GALADEN_DEFEND"] = new string[13]
		{
			"After the attack, Shadow Galaden's defense is permanently increased by 1.", "Después del ataque, la defensa del Galaden de sombra aumenta en 1 permanentemente.", "Après cette attaque, la défense de Galadombre augmente de 1 de façon permanente.", "Nach dem Angriff: Schatten-Galadens Verteidigung wird dauerhaft um 1 erhöht.", "Dopo il tuo attacco, la difesa del nemico Galaden d'Ombra aumenta permanentemente di 1.", "Após esse ataque, a defesa da Sombra de Galaden é permanentemente aumentada em 1.", "Po tym ataku obrona Cienia Galadena na stałe zwiększa się o 1.", "A támadás után Árny-Galaden védelme véglegesen megnő 1-gyel.", "攻击后，暗影加拉登的防御永久增加1。", "After the attack, Shadow Galaden's defense is permanently increased by 1.",
			"이 공격 후, 갈라덴의 그림자의 방어가 영구적으로 1만큼 증가합니다.", "После этой атаки защита Тени Галадена увеличивается на 1 до конца сценария.", "這次攻擊後，暗影葛雷登的防禦永久增加1。"
		},
		["ENEMY_EVIL_KEHLI"] = new string[13]
		{
			"Shadow Kehli", "Kehli de sombra", "Kehliombre", "Schatten-Kehli", "Kehli d'Ombra", "Sombra de Kehli", "Cień Kehli", "Árny-Kehli", "暗影克莉", "Shadow Kehli",
			"켈리의 그림자", "Тень Кели", "暗影喀莉"
		},
		["ENEMY_EVIL_SYRUS"] = new string[13]
		{
			"Shadow Syrus", "Syrus de sombra", "Syrombre", "Schatten-Syrus", "Syrus d'Ombra", "Sombra de Syrus", "Cień Syrusa", "Árny-Syrus", "暗影西鲁斯", "Shadow Syrus",
			"사이러스의 그림자", "Тень Сира", "暗影賽勒斯"
		},
		["ENEMY_EVIL_VAERIX"] = new string[13]
		{
			"Shadow Vaerix", "Vaerix de sombra", "Vaeriombre", "Schatten-Vaerix", "Vaerix d'Ombra", "Sombra de Vaerix", "Cień Vaerix", "Árny-Vaerix", "暗影瓦里克斯", "Shadow Vaerix",
			"배어릭스의 그림자", "Тень Ваерикса", "暗影瓦里克斯"
		},
		["ENEMY_FIREBREATHER_SING"] = new string[13]
		{
			"Firebreather", "Escupefuego", "crachefeu", "Feuerspeier", "Sputafuoco", "O Soprador de Chamas", "Ogniomiot", "Tűzokádó", "火焰吐息者", "Firebreather",
			"화염 숨결", "Огнедышащий", "火焰吐息者"
		},
		["ENEMY_LT_DRYS_PLURAL"] = new string[13]
		{
			"Lieutenant Drys", "Teniente Drys", "lieutenant Drys", "Leutnant Drys", "Tenente Drys", "Tenente Drys", "Porucznicy Drys", "Drys hadnagy", "副官拽斯", "Lieutenant Drys",
			"부관 드라이즈", "Лейтенант Драйс", "副官拽斯"
		},
		["ENEMY_LT_DRYS_SINGULAR"] = new string[13]
		{
			"Lieutenant Drys", "Teniente Drys", "lieutenant Drys", "Leutnant Drys", "Tenente Drys", "Tenente Drys", "Porucznik Drys", "Drys hadnagy", "副官拽斯", "Lieutenant Drys",
			"부관 드라이즈", "Лейтенант Драйс", "副官拽斯"
		},
		["ENEMY_LT_EIZ_PLURAL"] = new string[13]
		{
			"Lieutenant Eiz", "Teniente Eiz", "lieutenante Eiz", "Leutnant Eiz", "Tenente Eiz", "Tenente Eiz", "Porucznicy Eiz", "Eiz hadnagy", "副官伊兹", "Lieutenant Eiz",
			"부관 아이즈", "Лейтенант Эйз", "副官伊茲"
		},
		["ENEMY_LT_EIZ_SINGULAR"] = new string[13]
		{
			"Lieutenant Eiz", "Teniente Eiz", "lieutenante Eiz", "Leutnant Eiz", "Tenente Eiz", "Tenente Eiz", "Porucznik Eiz", "Eiz hadnagy", "副官伊兹", "Lieutenant Eiz",
			"부관 아이즈", "Лейтенант Эйз", "副官伊茲"
		},
		["ENEMY_LT_ZERAI_PLURAL"] = new string[13]
		{
			"Lieutenant Zerai", "Teniente Zerai", "lieutenant Zerai", "Leutnant Zerai", "Tenente Zerai", "Tenente Zerai", "Porucznicy Zerai", "Zerai hadnagy", "副官泽莱", "Lieutenant Zerai",
			"부관 제라이", "Лейтенант Зерай", "副官澤萊"
		},
		["ENEMY_LT_ZERAI_SINGULAR"] = new string[13]
		{
			"Lieutenant Zerai", "Teniente Zerai", "lieutenant Zerai", "Leutnant Zerai", "Tenente Zerai", "Tenente Zerai", "Porucznik Zerai", "Zerai hadnagy", "副官泽莱", "Lieutenant Zerai",
			"부관 제라이", "Лейтенант Зерай", "副官澤萊"
		},
		["ENEMY_MERCENARY_BLOODTHIRSTY_PLUR"] = new string[13]
		{
			"BLOODTHIRSTY MERCENARIES", "BLOODTHIRSTY MERCENARIES", "BLOODTHIRSTY MERCENARIES", "BLOODTHIRSTY MERCENARIES", "BLOODTHIRSTY MERCENARIES", "BLOODTHIRSTY MERCENARIES", "BLOODTHIRSTY MERCENARIES", "BLOODTHIRSTY MERCENARIES", "BLOODTHIRSTY MERCENARIES", "BLOODTHIRSTY MERCENARIES",
			"BLOODTHIRSTY MERCENARIES", "BLOODTHIRSTY MERCENARIES", "BLOODTHIRSTY MERCENARIES"
		},
		["ENEMY_MERCENARY_BLOODTHIRSTY_SING"] = new string[13]
		{
			"BLOODTHIRSTY MERCENARY", "BLOODTHIRSTY MERCENARY", "BLOODTHIRSTY MERCENARY", "BLOODTHIRSTY MERCENARY", "BLOODTHIRSTY MERCENARY", "BLOODTHIRSTY MERCENARY", "BLOODTHIRSTY MERCENARY", "BLOODTHIRSTY MERCENARY", "BLOODTHIRSTY MERCENARY", "BLOODTHIRSTY MERCENARY",
			"BLOODTHIRSTY MERCENARY", "BLOODTHIRSTY MERCENARY", "BLOODTHIRSTY MERCENARY"
		},
		["ENEMY_MERCENARY_FALLEN_PLUR"] = new string[13]
		{
			"FALLEN MERCENARIES", "FALLEN MERCENARIES", "FALLEN MERCENARIES", "FALLEN MERCENARIES", "FALLEN MERCENARIES", "FALLEN MERCENARIES", "FALLEN MERCENARIES", "FALLEN MERCENARIES", "FALLEN MERCENARIES", "FALLEN MERCENARIES",
			"FALLEN MERCENARIES", "FALLEN MERCENARIES", "FALLEN MERCENARIES"
		},
		["ENEMY_MERCENARY_FALLEN_SING"] = new string[13]
		{
			"FALLEN MERCENARY", "FALLEN MERCENARY", "FALLEN MERCENARY", "FALLEN MERCENARY", "FALLEN MERCENARY", "FALLEN MERCENARY", "FALLEN MERCENARY", "FALLEN MERCENARY", "FALLEN MERCENARY", "FALLEN MERCENARY",
			"FALLEN MERCENARY", "FALLEN MERCENARY", "FALLEN MERCENARY"
		},
		["ENEMY_MERCENARY_PLUR"] = new string[13]
		{
			"MERCENARIES", "MERCENARIES", "MERCENARIES", "MERCENARIES", "MERCENARIES", "MERCENARIES", "MERCENARIES", "MERCENARIES", "MERCENARIES", "MERCENARIES",
			"MERCENARIES", "MERCENARIES", "MERCENARIES"
		},
		["ENEMY_MERCENARY_SING"] = new string[13]
		{
			"MERCENARY", "MERCENARY", "MERCENARY", "MERCENARY", "MERCENARY", "MERCENARY", "MERCENARY", "MERCENARY", "MERCENARY", "MERCENARY",
			"MERCENARY", "MERCENARY", "MERCENARY"
		},
		["ENEMY_MERCENARY_WYRMBOUND_PLUR"] = new string[13]
		{
			"WYRMBOUND MERCENARIES", "WYRMBOUND MERCENARIES", "WYRMBOUND MERCENARIES", "WYRMBOUND MERCENARIES", "WYRMBOUND MERCENARIES", "WYRMBOUND MERCENARIES", "WYRMBOUND MERCENARIES", "WYRMBOUND MERCENARIES", "WYRMBOUND MERCENARIES", "WYRMBOUND MERCENARIES",
			"WYRMBOUND MERCENARIES", "WYRMBOUND MERCENARIES", "WYRMBOUND MERCENARIES"
		},
		["ENEMY_MERCENARY_WYRMBOUND_SING"] = new string[13]
		{
			"WYRMBOUND MERCENARY", "WYRMBOUND MERCENARY", "WYRMBOUND MERCENARY", "WYRMBOUND MERCENARY", "WYRMBOUND MERCENARY", "WYRMBOUND MERCENARY", "WYRMBOUND MERCENARY", "WYRMBOUND MERCENARY", "WYRMBOUND MERCENARY", "WYRMBOUND MERCENARY",
			"WYRMBOUND MERCENARY", "WYRMBOUND MERCENARY", "WYRMBOUND MERCENARY"
		},
		["ENEMY_MISTWITCH_PLUR"] = new string[13]
		{
			"Viper Legion Witches", "Brujas de la legión viperina", "sorciers de la Légion vipère", "Schlangenhexen", "Streghe della Legione della Vipera", "As Bruxas da Legião Víbora", "Wiedźmy Żmijowego Legionu", "Viperalégió-boszorkány", "蝰蛇军团女巫们", "Viper Legion Witches",
			"독사 군단 마녀들", "Ведьмы Змеиного легиона", "蝰蛇軍團女巫們"
		},
		["ENEMY_MISTWITCH_SING"] = new string[13]
		{
			"Viper Legion Witch", "Bruja de la legión viperina", "sorcier de la Légion vipère", "Schlangenhexe", "Strega della Legione della Vipera", "A Bruxa da Legião Víbora", "Wiedźma Żmijowego Legionu", "Viperalégió-boszorkány", "蝰蛇军团女巫", "Viper Legion Witch",
			"독사 군단 마녀", "Ведьма Змеиного легиона", "蝰蛇軍團女巫"
		},
		["ENEMY_Q11_OUTLAW_PRINCE"] = new string[13]
		{
			"Outlaw Prince", "Príncipe Forajido", "Prince Brigand", "Schattenprinz", "Principe Fuorilegge", "O Príncipe Fora-da-Lei", "Książę Banita", "Számkivetett Herceg", "法外王子", "Outlaw Prince",
			"무법의 군주", "Принц Воров", "法外王子"
		},
		["ENEMY_Q4_VAGABOND_PLUR"] = new string[13]
		{
			"Vagabonds", "Vagabundos", "Vagabond", "Vagabunden", "Vagabondi", "Os Andarilhos", "Włóczędzy", "Kóborló", "浪客们", "Vagabonds",
			"방랑자들", "Бродяги", "浪客們"
		},
		["ENEMY_Q4_VAGABOND_SING"] = new string[13]
		{
			"Dreaming Vagabond", "Vagabundo dormido", "Vagabond", "Traumvagabund", "Vagabondo Sognatore", "O Andarilho dos Sonhos", "Włóczęga", "Álmodó Kóborló", "入梦的浪客", "Dreaming Vagabond",
			"꿈꾸는 방랑자", "Бродяга", "浪客"
		},
		["ENEMY_Q7_BANDIT_SNIPER_PLUR"] = new string[13]
		{
			"Bandit Snipers", "Bandidos tiradores", "bandits francs-tireurs", "Scharfschützen-Banditen", "Banditi Cecchini", "Os Bandidos Atiradores", "Bandyci snajperzy", "Mesterlövész bandita", "恶匪狙击手们", "Bandit Snipers",
			"도적 저격수들", "Бандиты-стрелки", "盜賊狙擊手們"
		},
		["ENEMY_Q7_BANDIT_SNIPER_SING"] = new string[13]
		{
			"Bandit Sniper", "Bandido tirador", "bandit franc-tireur", "Scharfschützen-Bandit", "Bandito Cecchino", "O Bandido Atirador", "Bandyta snajper", "Mesterlövész bandita", "恶匪狙击手", "Bandit Sniper",
			"도적 저격수", "Бандит-стрелок", "盜賊狙擊手"
		},
		["ENEMY_Q7_XENITH"] = new string[13]
		{
			"Wing Captain Xenith", "Capitán de ala Xenith", "capitaine Xenith", "Geschwaderhauptmann Xenith", "Xenith", "Capitão Alado Xenith", "Kapitan Xenith", "Xenith szárnyparancsnok", "龙翼队长泽尼斯", "Wing Captain Xenith",
			"날개 사령관 제니스", "Капитан крыла Зенит", "龍翼隊長澤尼斯"
		},
		["ENEMY_Q7_XENITH_DEFEND"] = new string[13]
		{
			"<b>Beat of Wings:</b> Unless you spend 1 <style=Term><link=TERM_SURGE>\uf5e1</link></style> to cancel this, each hero adjacent to Xenith moves 1 space away from Xenith.", "<b>Batir de alas:</b> A menos que gastes 1 <style=Term><link=TERM_SURGE>\uf5e1</link></style> para cancelar esto, cada héroe adyacente a Xenith se mueve 1 casilla alejándose de Xenith.", "<b>Battement d’ailes\u00a0:</b> à moins de dépenser 1 <style=Term><link=TERM_SURGE>\uf5e1</link></style> pour annuler cet effet, chaque Héros adjacent à Xenith se déplace de 1 case à l’écart de lui.", "<b>FLÜGELSCHLAG.</b> Jeder Held, der benachbart zu Xenith ist, wird 1 Feld von Xenith wegbewegt, es sei denn, du gibst 1 <style=Term><link=TERM_SURGE>\uf5e1</link></style> aus, um dies abzuwenden.", "<b>Battito d'Ali:</b> A meno che tu non spenda 1 <style=Term><link=TERM_SURGE>\uf5e1</link></style> per annullare questo effetto, ogni eroe adiacente a Xenith si muove di 1 casella allontanandosi da Xenith.", "<b>Bater de Asas:</b> exceto se você gastar 1 <style=Term><link=TERM_SURGE>\uf5e1</link></style> para cancelar isso, cada herói adjacente a Xenith é afastado 1 espaço dele.", "<b>Łopot skrzydeł:</b> Jeśli nie zużyjesz 1 <style=Term><link=TERM_SURGE>\uf5e1</link></style>, żeby anulować ten efekt, każdy bohater sąsiadujący z Xenithem zostaje odepchnięty od niego o 1 pole.", "<b>Szárnycsapások:</b> Hacsak el nem költesz 1 <style=Term><link=TERM_SURGE>\uf5e1</link></style>-t, hogy ezt semlegesítsd, a Xenith szomszédságában tartózkodó összes hős elmozog 1 mezőt Xenithtől.", "<b>振翅：</b>除非你花费1<style=Term><link=TERM_SURGE>\uf5e1</link></style>以取消，否则每位与泽尼斯相邻的英雄远离其移动1格。", "<b>Beat of Wings:</b> Unless you spend 1 <style=Term><link=TERM_SURGE>\uf5e1</link></style> to cancel this, each hero adjacent to Xenith moves 1 space away from Xenith.",
			"<b>날개 퍼덕이기:</b> 당신이 1 <style=Term><link=TERM_SURGE>\uf5e1</link></style>를 소비하여 취소하지 않으면, 제니스에게 인접한 각 영웅은 제니스에게서 멀어지게끔 1칸 밀려납니다.", "<b>Удар крыльев:</b> если вы не потратите 1 <style=Term><link=TERM_SURGE>\uf5e1</link></style> для отмены этого эффекта, каждый герой на соседней с Зенитом клетке перемещается на 1 клетку прочь от него.", "<b>振翅：</b>除非你花費1<style=Term><link=TERM_SURGE>\uf5e1</link></style>以取消，否則每位與澤尼斯相鄰的英雄被推離其1格。"
		},
		["ENEMY_Q8_BOSS_NEKRUL"] = new string[13]
		{
			"Ne'Krul", "Ne'Krul", "Ne’Krul", "Ne’Krul", "Ne'Krul", "Ne’Krul", "Ne’Krul", "Ne'Krul", "内科鲁", "Ne'Krul",
			"네크룰", "Не'Крула", "內科魯"
		},
		["ENEMY_Q8_XENITH"] = new string[13]
		{
			"Wing Captain Xenith", "Capitán de ala Xenith", "capitaine Xenith", "Xenith", "Xenith", "Capitão Alado Xenith", "Kapitan Xenith", "Xenith szárnyparancsnok", "龙翼队长泽尼斯", "Wing Captain Xenith",
			"날개 사령관 제니스", "Капитан крыла Зенит", "龍翼隊長澤尼斯"
		},
		["ENEMY_REANIMATE_1_PLUR"] = new string[13]
		{
			"REANIMATES", "REANIMATES", "REANIMATES", "REANIMATES", "REANIMATES", "REANIMATES", "REANIMATES", "REANIMATES", "REANIMATES", "REANIMATES",
			"REANIMATES", "REANIMATES", "REANIMATES"
		},
		["ENEMY_REANIMATE_1_SING"] = new string[13]
		{
			"REANIMATE", "REANIMATE", "REANIMATE", "REANIMATE", "REANIMATE", "REANIMATE", "REANIMATE", "REANIMATE", "REANIMATE", "REANIMATE",
			"REANIMATE", "REANIMATE", "REANIMATE"
		},
		["ENEMY_SALAMANDER_1_PLUR"] = new string[13]
		{
			"SALAMANDERS", "SALAMANDERS", "SALAMANDERS", "SALAMANDERS", "SALAMANDERS", "SALAMANDERS", "SALAMANDERS", "SALAMANDERS", "SALAMANDERS", "SALAMANDERS",
			"SALAMANDERS", "SALAMANDERS", "SALAMANDERS"
		},
		["ENEMY_SALAMANDER_1_SING"] = new string[13]
		{
			"SALAMANDER", "SALAMANDER", "SALAMANDER", "SALAMANDER", "SALAMANDER", "SALAMANDER", "SALAMANDER", "SALAMANDER", "SALAMANDER", "SALAMANDER",
			"SALAMANDER", "SALAMANDER", "SALAMANDER"
		},
		["ENEMY_SALAMANDER_MOLTEN_PLUR"] = new string[13]
		{
			"MOLTEN SALAMANDERS", "MOLTEN SALAMANDERS", "MOLTEN SALAMANDERS", "MOLTEN SALAMANDERS", "MOLTEN SALAMANDERS", "MOLTEN SALAMANDERS", "MOLTEN SALAMANDERS", "MOLTEN SALAMANDERS", "MOLTEN SALAMANDERS", "MOLTEN SALAMANDERS",
			"MOLTEN SALAMANDERS", "MOLTEN SALAMANDERS", "MOLTEN SALAMANDERS"
		},
		["ENEMY_SALAMANDER_MOLTEN_SING"] = new string[13]
		{
			"MOLTEN SALAMANDER", "MOLTEN SALAMANDER", "MOLTEN SALAMANDER", "MOLTEN SALAMANDER", "MOLTEN SALAMANDER", "MOLTEN SALAMANDER", "MOLTEN SALAMANDER", "MOLTEN SALAMANDER", "MOLTEN SALAMANDER", "MOLTEN SALAMANDER",
			"MOLTEN SALAMANDER", "MOLTEN SALAMANDER", "MOLTEN SALAMANDER"
		},
		["ENEMY_THE_BAILIFF"] = new string[13]
		{
			"Bailiff Gorzae", "Alguacil Gorzae", "huissière Gorzae", "Gerichtsdienerin Gorzae", "Ufficiale Giudiziaria Gorzae", "Oficial de Justiça Gorzae", "Nadzorczyni Gorzae", "Bailiff Gorzae", "法警戈泽尔", "Bailiff Gorzae",
			"Bailiff Gorzae", "Пристав Горзэ", "法警歌札爾"
		},
		["ENEMY_VAMPIRE_1_PLUR"] = new string[13]
		{
			"VAMPIRES", "VAMPIRES", "VAMPIRES", "VAMPIRES", "VAMPIRES", "VAMPIRES", "VAMPIRES", "VAMPIRES", "VAMPIRES", "VAMPIRES",
			"VAMPIRES", "VAMPIRES", "VAMPIRES"
		},
		["ENEMY_VAMPIRE_1_SING"] = new string[13]
		{
			"VAMPIRE", "VAMPIRE", "VAMPIRE", "VAMPIRE", "VAMPIRE", "VAMPIRE", "VAMPIRE", "VAMPIRE", "VAMPIRE", "VAMPIRE",
			"VAMPIRE", "VAMPIRE", "VAMPIRE"
		},
		["ENEMY_VIPER_1_PLUR"] = new string[13]
		{
			"VIPER LEGIONNAIRES", "VIPER LEGIONNAIRES", "VIPER LEGIONNAIRES", "VIPER LEGIONNAIRES", "VIPER LEGIONNAIRES", "VIPER LEGIONNAIRES", "VIPER LEGIONNAIRES", "VIPER LEGIONNAIRES", "VIPER LEGIONNAIRES", "VIPER LEGIONNAIRES",
			"VIPER LEGIONNAIRES", "VIPER LEGIONNAIRES", "VIPER LEGIONNAIRES"
		},
		["ENEMY_VIPER_1_SING"] = new string[13]
		{
			"VIPER LEGIONNAIRE", "VIPER LEGIONNAIRE", "VIPER LEGIONNAIRE", "VIPER LEGIONNAIRE", "VIPER LEGIONNAIRE", "VIPER LEGIONNAIRE", "VIPER LEGIONNAIRE", "VIPER LEGIONNAIRE", "VIPER LEGIONNAIRE", "VIPER LEGIONNAIRE",
			"VIPER LEGIONNAIRE", "VIPER LEGIONNAIRE", "VIPER LEGIONNAIRE"
		},
		["PROFESSOR_GREYSDON"] = new string[13]
		{
			"Professor Greysdon", "Profesor Greysdon", "professeur Greysdon", "Professor Greysdon", "Greysdon", "Professor Greysdon", "Profesor Greysdon", "Greysdon professzor", "格雷斯登教授。", "Professor Greysdon",
			"그레이스던 교수", "Профессор Грейсдон", "格雷斯登教授。"
		},
		["Q13_ENEMY_DEFEND_FLAME_ZEALOT"] = new string[13]
		{
			"<b>Wave of Heat:</b> During this attack, if you did not roll a <style=Term><link=TERM_SURGE>\uf5e1</link></style>, suffer 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style>.", "<b>Oleada de calor:</b> Durante este ataque, si no sacaste un <style=Term><link=TERM_SURGE>\uf5e1</link></style>, sufre 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style>.", "<b>Vague de chaleur\u00a0:</b> si vous n’avez obtenu aucune <style=Term><link=TERM_SURGE>\uf5e1</link></style> pendant cette attaque, subissez 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style>.", "<b>HITZEWELLE.</b> Während dieses Angriffs: Falls du keine <style=Term><link=TERM_SURGE>\uf5e1</link></style> gewürfelt hast, erleidest du 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style>.", "<b>Ondata di Calore:</b> Durante il tuo attacco, se non hai tirato un <style=Term><link=TERM_SURGE>\uf5e1</link></style>, subisci 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style>.", "<b>Onda de Calor:</b> durante este ataque, se você não rolou um <style=Term><link=TERM_SURGE>\uf5e1</link></style>, sofra 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style>.", "<b>Fala gorąca:</b> Jeśli podczas tego ataku nie wyrzucisz <style=Term><link=TERM_SURGE>\uf5e1</link></style>, przyjmij 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style>.", "<b>Hőhullám:</b> A támadás után, ha nem dobtál <style=Term><link=TERM_SURGE>\uf5e1</link></style>-t, elszenvedsz 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style>-ot.", "<b>灼热波动：</b>这次攻击期间，如果你没有掷出<style=Term><link=TERM_SURGE>\uf5e1</link></style>，承受1<style=Term><link=TERM_FATIGUE>\uf5e3</link></style>。", "<b>Wave of Heat:</b> During this attack, if you did not roll a <style=Term><link=TERM_SURGE>\uf5e1</link></style>, suffer 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style>.",
			"<b>열파:</b> 이 공격 중, <style=Term><link=TERM_SURGE>\uf5e1</link></style>을 하나도 굴리지 못하면, 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style>를 받습니다.", "<b>Волна жара:</b> во время этой атаки, если вам не выпал <style=Term><link=TERM_SURGE>\uf5e1</link></style>, получите 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style>.", "<b>灼熱波動：</b>這次攻擊中，如果你沒有擲出<style=Term><link=TERM_SURGE>\uf5e1</link></style>，承受1<style=Term><link=TERM_FATIGUE>\uf5e3</link></style>。"
		},
		["Q13_ENEMY_DEFEND_GREYSDON"] = new string[13]
		{
			"<b>Wave of Heat:</b> After this attack, suffer 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style>.", "<b>Oleada de calor:</b> Después de este ataque, sufre 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style>.", "<b>Vague de chaleur\u00a0:</b> après cette attaque, subissez 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style>.", "<b>HITZEWELLE.</b> Nach diesem Angriff: Du erleidest 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style>.", "<b>Vampa di Calore:</b> Dopo il tuo attacco, subisci 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style>.", "<b>Onda de Calor:</b> após este ataque, sofra 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style>.", "<b>Fala gorąca:</b> Po tym ataku przyjmij 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style>.", "<b>Hőhullám:</b> E támadás után, elszenvedsz 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style>-ot.", "<b>灼热波动：</b>这次攻击后，承受1<style=Term><link=TERM_FATIGUE>\uf5e3</link></style>。", "<b>Wave of Heat:</b> After this attack, suffer 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style>.",
			"<b>열파:</b> 이 공격 후, 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style>를 받습니다.", "<b>Волна жара:</b> после этой атаки получите 1 <style=Term><link=TERM_FATIGUE>\uf5e3</link></style>.", "<b>灼熱波動：</b>這次攻擊後，承受1<style=Term><link=TERM_FATIGUE>\uf5e3</link></style>。"
		},
		["Q13_ENEMY_FLAME_ZEALOT_PLUR"] = new string[13]
		{
			"Dragonbound Zealots", "Fanáticos dracónicos", "fanatiques draconiques", "Drachenfanatiker", "Zeloti Draconici", "Os Zelotes Dracônicos", "Smoczy fanatycy", "Sárkánylelkű Zelóták", "龙界狂热者们", "Dragonbound Zealots",
			"드래곤바운드 광신자들", "Фанатики-драконопоклонники", "龍界狂熱者們"
		},
		["Q13_ENEMY_FLAME_ZEALOT_SING"] = new string[13]
		{
			"Dragonbound Zealot", "Fanático dracónico", "fanatique draconique", "Drachenfanatiker", "Zelota Draconico", "O Zelote Dracônico", "Smoczy fanatyk", "Sárkánylelkű Zelóta", "龙界狂热者", "Dragonbound Zealot",
			"드래곤바운드 광신자", "Фанатик-драконопоклонник", "龍界狂熱者"
		},
		["Q13_ENEMY_GREYSDON_PLUR"] = new string[13]
		{
			"Greysdon", "Greysdon", "professeur Greysdon", "Greysdon", "Greysdon", "Greysdon", "Greysdon", "Greysdon", "格雷斯登", "Greysdon",
			"그레이스던", "Грейсдон", "格雷斯登"
		},
		["Q13_ENEMY_GREYSDON_SING"] = new string[13]
		{
			"Greysdon", "Greysdon", "professeur Greysdon", "Greysdon", "Greysdon", "Greysdon", "Greysdon", "Greysdon", "格雷斯登", "Greysdon",
			"그레이스던", "Грейсдон", "格雷斯登"
		},
		["Q14_DEFEND_XENITH"] = new string[13]
		{
			"<b>Wing Buffet:</b> After this attack, <style=Term><link=TERM_SHIFT>shift</link></style> 1 space away from Xenith.", "<b>Zarandeo de ala:</b> Después de este ataque, realiza <style=Term><link=TERM_SHIFT>Desplazamiento</link></style> 1 casilla alejándote de Xenith.", "<b>Battement d’ailes\u00a0:</b> après cette attaque, <b><style=Term><link=TERM_SHIFT>Glissez</link></style> de 1</b> à l’écart de Xenith.", "<b>FLÜGELSCHLAG.</b> Nach diesem Angriff: Mache 1 <style=Term><link=TERM_SHIFT>Schritt</link></style> von Xenith weg.", "<b>Soffio d'Ala:</b> Dopo il tuo attacco, <style=Term><link=TERM_SHIFT>scatta</link></style> 1 allontanandoti dal nemico Xenith.", "<b>Golpe Alado:</b> após este ataque, <style=Term><link=TERM_SHIFT>desloque</link></style> 1 espaço se afastando de Xenith.", "<b>Uderzenie skrzydłem:</b> Gdy zakończysz atak na tego wroga, wykonaj <style=Term><link=TERM_SHIFT>przemieszczenie</link></style> 1, odsuwając się od Xenitha.", "<b>Szárnycsapás:</b> A támadás után <style=Term><link=TERM_SHIFT>elmozdul</link></style> 1 mezővel Xenithtől távolodva.", "<b>龙翼猛击：</b>这次攻击后，向着远离泽尼斯的方向<style=Term><link=TERM_SHIFT>移形</link></style>1个格子。", "<b>Wing Buffet:</b> After this attack, <style=Term><link=TERM_SHIFT>shift</link></style> 1 space away from Xenith.",
			"<b>날갯짓:</b> 공격 후, 제니스에게서 1칸 멀어지게끔 <style=Term><link=TERM_SHIFT>기동</link></style>합니다.", "<b>Удар крыльев:</b> после этой атаки совершите <style=Term><link=TERM_SHIFT>шаг</link></style> 1 прочь от той клетки, где находится Зенит.", "<b>龍翼猛擊：</b>這次攻擊後，向著遠離澤尼斯的方向<style=Term><link=TERM_SHIFT>瞬步</link></style>1個格子。"
		},
		["Q14_XENITH_NAME"] = new string[13]
		{
			"Wing Captain Xenith", "Capitán de ala Xenith", "capitaine d’escadron Xenith", "Xenith", "Xenith", "Capitão Alado Xenith", "Kapitan Xenith", "Xenith szárnyparancsnok", "龙翼队长泽尼斯", "Wing Captain Xenith",
			"날개 사령관 제니스", "Капитан крыла Зенит", "龍翼隊長澤尼斯"
		},
		["Q1_BOSS_NAME"] = new string[13]
		{
			"Ne'Krul", "Ne'Krul", "Ne’Krul", "Ne’Krul", "Ne'Krul", "Ne’Krul", "Ne’Krul", "Ne'Krul", "内科鲁", "Ne'Krul",
			"네크룰", "Не'Крула", "內科魯"
		},
		["Q2_GOLEM"] = new string[13]
		{
			"Kehli's Mistake", "El error de Kehli", "l’Erreur de Kehli", "Kehlis Fehler", "Errore di Kehli", "O Erro de Kehli", "Błąd Kehli", "Kehli Hibája", "克莉的疏忽", "Kehli's Mistake",
			"켈리의 실수", "Ошибка Кели", "喀莉的疏忽"
		},
		["Q8_DEFEND_XENITH"] = new string[13]
		{
			"<b>Wing Buffet:</b> After the attack, <style=Term><link=TERM_SHIFT>shift</link></style> 1 space away from Xenith.", "<b>Zarandeo de ala:</b> Después del ataque, realiza <style=Term><link=TERM_SHIFT>Desplazamiento</link></style> 1 casilla alejándote de Xenith.", "<b>Battement d’ailes\u00a0:</b> après l’attaque, <b><style=Term><link=TERM_SHIFT>Glissez</link></style> de 1</b> à l’écart de Xenith.", "<b>FLÜGELSCHLAG.</b> Nach dem Angriff: Mache 1 <style=Term><link=TERM_SHIFT>Schritt</link></style> von Xenith weg.", "<b>Soffio d'Ala:</b> Dopo il tuo attacco, <style=Term><link=TERM_SHIFT>scatta</link></style> 1 allontanandoti dal nemico Xenith.", "<b>Golpe Alado:</b> após o ataque, <style=Term><link=TERM_SHIFT>desloque</link></style> 1 espaço se afastando de Xenith.", "<b>Uderzenie skrzydłem:</b> Po tym ataku wykonaj <style=Term><link=TERM_SHIFT>przemieszczenie</link></style> 1, odsuwając się od Xenitha.", "<b>Szárnycsapás:</b> A támadás után <style=Term><link=TERM_SHIFT>elmozdul</link></style> 1 mezővel Xenithtől távolodva.", "<b>龙翼猛击：</b>攻击后，向着远离泽尼斯的方向<style=Term><link=TERM_SHIFT>移形</link></style>1个格子。", "<b>Wing Buffet:</b> After the attack, <style=Term><link=TERM_SHIFT>shift</link></style> 1 space away from Xenith.",
			"<b>날갯짓:</b> 공격 후, 제니스에게서 1칸 멀어지게끔 <style=Term><link=TERM_SHIFT>기동</link></style>합니다.", "<b>Удар крыльев:</b> после атаки совершите <style=Term><link=TERM_SHIFT>шаг</link></style> 1 прочь от той клетки, где находится Зенит.", "<b>龍翼猛擊：</b>攻擊後，向著遠離澤尼斯的方向<style=Term><link=TERM_SHIFT>瞬步</link></style>1個格子。"
		},
		["Q8_GYLDREN"] = new string[13]
		{
			"Gyldren", "Gyldren", "Gyldren", "Gyldren", "Gyldren", "Gyldren", "Gyldren", "Gyldren", "吉德伦", "Gyldren",
			"길드렌", "Гильдрен", "吉德倫"
		},
		["Q9_ENEMY_NEKRUL"] = new string[13]
		{
			"Ne'Krul", "Ne'Krul", "Ne’Krul", "Ne’Krul", "Ne'Krul", "Ne’Krul", "Ne’Krul", "Ne'Krul", "内科鲁", "Ne'Krul",
			"네크룰", "Не'Крула", "內科魯"
		},
		["SQ2_NECROMANCER_NAME"] = new string[13]
		{
			"Necromancer", "Nigromante", "nécromancien", "Totenbeschwörer", "Necromante", "Necromante", "Nekromanta", "Nekromanta", "死灵法师", "Necromancer",
			"강령술사", "Некромант", "死靈法師"
		}
	};
}
