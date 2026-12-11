# Galda spēles: Cirks un Dambrete

Unity projekts ar divām vairāku spēlētāju galda spēlēm, kas izmanto vienus un tos pašus tēlus, iestatījumus un sasniegumu tabulu:

- **Cirks** - spēlētājs sacenšas ar datora pretiniekiem, metot 3D kauliņu un lecot pa 20 lauciņu laukumu. Uzvar tas, kurš pirmais sasniedz finišu.
- **Dambrete** - 2.5D dambrete uz 8x8 galdiņa, kur kauliņi ir paši tēli. Var spēlēt pret datoru vai divatā pie viena datora, un uz galdiņa ir paātrinoši un kavējoši speciālie lauciņi.

Dambrete ir izstrādāta Git zarā `dambrete`.
<img width="1342" height="754" alt="image" src="https://github.com/user-attachments/assets/788325fa-0f76-47dd-a8ae-36debafd03b5" />

## Spēles izvēle

Galvenajā izvēlnē spied **Start**. Tēla izvēles logā blakus vārda laukam ir divas cilnes:

| Cilne | Ko izvēlas zem vārda lauka |
|---|---|
| **CIRCUS** | botu skaitu (1-7) |
| **CHECKERS** | **VS BOT** (pret datoru) vai **2 PLAYERS** (divi spēlētāji pie viena datora); izvēloties **2 PLAYERS**, parādās otrs lauks otrā spēlētāja vārdam |

Izvēlētā spēle tiek atcerēta arī nākamajā reizē. Poga **Continue** rāda tikai izvēlētās spēles saglabāto gaitu.

## Cirks - kā spēlēt

1. Galvenajā izvēlnē spied **Start** un izvēlies cilni **CIRCUS**.
2. Ar bultiņām izvēlies tēlu, ievadi vārdu (vismaz 3 burti) un izvēlies botu skaitu (1-7).
3. Spied pogu ar spēļu kontrolieri, lai sāktu jaunu spēli.
4. Pirmais gājiens vienmēr ir spēlētājam. Uzspied uz kauliņa, lai to uzmestu.
5. Tēls pārlec tik lauciņus, cik parādīja kauliņš. Pēc tam pēc kārtas met boti.
6. Uzvar tas, kurš pirmais sasniedz lauciņu **FINISH**.

<img width="1335" height="761" alt="image" src="https://github.com/user-attachments/assets/d0235a0d-d7db-4feb-b671-db5b046d17fd" />


### Cirka vadība

| Darbība | Taustiņš |
|---|---|
| Uzmest kauliņu | Kreisais peles klikšķis uz kauliņa |
| Pauze / turpināt | `Esc` |

### Cirka lauciņi

| Lauciņš | Krāsa | Efekts |
|---|---|---|
| START | zila | sākuma lauciņš |
| +2 / +3 | zaļa | lec uz priekšu par norādīto lauciņu skaitu |
| ROLL AGAIN | oranža | met kauliņu vēlreiz |
| -2 / -3 / -6 | sarkana | krīt atpakaļ par norādīto lauciņu skaitu |
| SKIP | violeta | izlaid nākamo gājienu |
| FINISH | dzeltena | uzvara |

Zaļie un oranžie lauciņi ir "labie", sarkanie un violetie - "kaitējošie". Efekti neķēdējas: ja pēc lēciena nonāc uz cita īpašā lauciņa, tas nostrādā tikai nākamajā reizē.

<img width="1348" height="759" alt="image" src="https://github.com/user-attachments/assets/31b508e8-0d1c-48c1-b906-a848d781ac32" />


## Dambrete - kā spēlēt

1. Galvenajā izvēlnē spied **Start** un izvēlies cilni **CHECKERS**.
2. Izvēlies tēlu, ievadi vārdu un izvēlies **VS BOT** vai **2 PLAYERS**. Spēlējot divatā, ievadi arī otrā spēlētāja vārdu (vismaz 3 burti); tas tiek atcerēts nākamajai reizei.
3. Tavi kauliņi ir gaišie un stāv galdiņa apakšā, un pirmais gājiens vienmēr ir tavs. Pretiniekam ir sarkanie kauliņi un cits tēls.
4. Uzspied uz sava kauliņa (izgaismoti dzelteni ir tie, ar kuriem var iet), tad uz baltā izgaismotā lauciņa, uz kuru iet.
5. Ja sitienam ir vairāki lēcieni, tos izdara pa vienam, katru reizi uzspiežot nākamo lauciņu.

### Noteikumi

Spēle notiek pēc latviešu (krievu) dambretes noteikumiem:

- kauliņi atrodas tikai uz tumšajiem lauciņiem, katram spēlētājam ir 12 kauliņi;
- vienkāršs kauliņš iet pa diagonāli vienu lauciņu uz priekšu, bet sist var gan uz priekšu, gan atpakaļ;
- sist ir obligāti, un sitiens turpinās, kamēr var sist vēl (vairāki lēcieni vienā gājienā);
- kauliņš, kas sasniedz pretējo malu, kļūst par **dāmu** (zem tēla parādās zelta disks); ja tas notiek sitiena vidū, dāma turpina sist;
- dāma iet un sit pa visu diagonāli jebkurā attālumā;
- zaudē tas, kuram vairs nav kauliņu vai nav neviena iespējama gājiena;
- ja 30 dāmu gājienos pēc kārtas neviens neko nesit, uzvar tas, kuram ir vairāk kauliņu (dāma skaitās kā divi), bet vienādā gadījumā ir neizšķirts.

### Speciālie lauciņi

Katrā spēlē lauciņi tiek izvietoti nejauši, bet vienmēr spoguļattēlā abās galdiņa pusēs, lai spēle būtu godīga. Efekts nostrādā, kad kauliņš gājiena beigās nonāk uz lauciņa.

| Lauciņš | Krāsa | Veids | Efekts |
|---|---|---|---|
| BOOST | zaļa | paātrinošs | vēl viens gājiens (nestrādā gājienā, kas jau ir iegūts ar BOOST) |
| CROWN | dzeltena | paātrinošs | kauliņš uzreiz kļūst par dāmu; lauciņš pēc tam pazūd |
| TRAP | sarkana | kavējošs | kauliņš tiek atstumts vienu lauciņu atpakaļ uz savu pusi; lauciņš pēc tam pazūd |
| ICE | zila | kavējošs | spēlētājs izlaiž nākamo gājienu; lauciņš pēc tam pazūd |

### Animācijas, kursors un skaņas

- Galdiņš stāv uz koka spēļu galda ar zaļu filca paklāju, apkārt ir kauliņi, klade, zīmulis un figūriņas.

- Tēli iet pa diagonāli ar iešanas animāciju, sitot pietupjas un pārlec pāri pretiniekam, bet nositais tēls nomirst un iegrimst galdā.
- Uz TRAP lauciņa tēls notrīc un iet atpakaļgaitā, uz ICE kļūst zilgans, bet kļūstot par dāmu, palec.
- Beigās uzvarētāja tēli lēkā, zaudētāja tēli nomirst.
- Kursors mainās, kad tas ir virs kauliņa, ar kuru var iet, vai virs lauciņa, uz kuru var iet. Izgaismots tiek arī pēdējais gājiens.
- Skaņas ir kauliņa izvēlei, gājienam, sitienam, dāmai, speciālajiem lauciņiem un kļūdainam klikšķim, kā arī uzvaras melodija.

### Dambretes vadība

| Darbība | Taustiņš |
|---|---|
| Izvēlēties kauliņu / lauciņu | Kreisais peles klikšķis |
| Pauze / turpināt | `Esc` |

## Punkti un sasniegumu tabula

Kad kāds uzvar, rezultāts tiek saglabāts sasniegumu tabulā (**Leaderboard**). Abām spēlēm ir atsevišķi saraksti, ko pārslēdz ar cilnēm **Circus** un **Checkers** tabulas apakšā. Pēc spēles tabula atveras tās spēles cilnē, kas spēlēta pēdējā. Pauzē pavadītais laiks netiek skaitīts. Katrā sarakstā redzami 10 labākie rezultāti ar tēla attēlu, vārdu, laiku un punktiem.

| Spēle | Kolonna | Punkti |
|---|---|---|
| Cirks | kaitējošo lauciņu skaits | 1000 - 2 par katru sekundi - 50 par katru kaitējošo lauciņu |
| Dambrete | zaudētie kauliņi / TRAP un ICE reizes | 1000 - 1 par katru sekundi - 40 par katru zaudēto kauliņu - 30 par katru TRAP vai ICE |

Poga **Reset** izdzēš tās spēles rezultātus, kuras cilne ir atvērta. Lai nejauši neizdzēstu, poga vispirms jautā **Sure?** un rezultāti tiek izdzēsti tikai pēc otrā klikšķa (3 sekunžu laikā). Otras spēles rezultāti paliek.

<img width="1232" height="750" alt="image" src="https://github.com/user-attachments/assets/1b35eec0-061a-43b7-94b6-a575813c3777" />

## Saglabāšana

- **Iestatījumi** (mūzikas un skaņas efektu skaļums, spilgtums, izšķirtspēja, loga režīms, grafikas kvalitāte) tiek saglabāti pēc pogas **Apply** nospiešanas un paliek spēkā visās ainās arī pēc spēles aizvēršanas.
<img width="1286" height="744" alt="image" src="https://github.com/user-attachments/assets/fd4d7bdd-d955-4851-b701-4081861fdd28" />

- **Spēles gaita** (abām spēlēm atsevišķi) tiek saglabāta automātiski katra gājiena sākumā, kā arī izejot no spēles caur pauzes izvēlni vai aizverot spēli. Dambretei tiek saglabāts arī speciālo lauciņu izvietojums un pretinieka tēls.
- Ja no pauzes izvēlnes atver **Settings** vai **Leaderboard**, poga **Back** atgriež atpakaļ spēlē tieši tur, kur palika.
- Tēla izvēles logā poga **Continue** ļauj turpināt izvēlētās spēles (cilnes) saglabāto gaitu. Tā ir redzama tikai tad, ja saglabāta spēle eksistē.
- Kad spēle beidzas ar uzvaru vai neizšķirtu, saglabātā spēle tiek izdzēsta.



Saglabātie faili atrodas `Application.persistentDataPath` mapē:

- `savegame.json` - nepabeigtā cirka spēle
- `savegame_checkers.json` - nepabeigtā dambretes spēle
- `leaderboard.json` - cirka sasniegumu tabula
- `leaderboard_checkers.json` - dambretes sasniegumu tabula

Windows datorā tā parasti ir `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Board_game`.

## Izmantotie resursi

- Dambretes galdiņš, kauliņi un rotājumi uz galda: Unity Asset Store pakete **Board Game Essentials** (`Assets/DanielRiches/BoardGameEssentials`).
