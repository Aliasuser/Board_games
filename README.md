# Cirka galda spēle

Vairāku spēlētāju galda spēle, kas veidota ar Unity. Spēlētājs izvēlas tēlu, ievada savu vārdu un sacenšas ar datora pretiniekiem, metot 3D kauliņu un lecot pa 20 lauciņu laukumu. Uzvar tas, kurš pirmais sasniedz finišu.
<img width="1342" height="754" alt="image" src="https://github.com/user-attachments/assets/788325fa-0f76-47dd-a8ae-36debafd03b5" />

## Kā spēlēt

1. Galvenajā izvēlnē spied **Start**.
2. Ar bultiņām izvēlies tēlu, ievadi vārdu (vismaz 3 burti) un izvēlies botu skaitu (1-7).
3. Spied pogu ar spēļu kontrolieri, lai sāktu jaunu spēli.
4. Pirmais gājiens vienmēr ir spēlētājam. Uzspied uz kauliņa, lai to uzmestu.
5. Tēls pārlec tik lauciņus, cik parādīja kauliņš. Pēc tam pēc kārtas met boti.
6. Uzvar tas, kurš pirmais sasniedz lauciņu **FINISH**.

<img width="1335" height="761" alt="image" src="https://github.com/user-attachments/assets/d0235a0d-d7db-4feb-b671-db5b046d17fd" />


### Vadība

| Darbība | Taustiņš |
|---|---|
| Uzmest kauliņu | Kreisais peles klikšķis uz kauliņa |
| Pauze / turpināt | `Esc` |

## Lauciņi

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


## Punkti un sasniegumu tabula

Kad kāds uzvar, rezultāts tiek saglabāts sasniegumu tabulā (**Leaderboard**). Jo ātrāk uzvari un jo mazāk reižu uzkāp uz kaitējošiem lauciņiem, jo vairāk punktu. Pauzē pavadītais laiks netiek skaitīts. Tabulā redzami 10 labākie rezultāti ar tēla attēlu, vārdu, laiku, kaitējošo lauciņu skaitu un punktiem.

<img width="1232" height="750" alt="image" src="https://github.com/user-attachments/assets/1b35eec0-061a-43b7-94b6-a575813c3777" />

## Saglabāšana

- **Iestatījumi** (mūzikas un skaņas efektu skaļums, spilgtums, izšķirtspēja, loga režīms, grafikas kvalitāte) tiek saglabāti pēc pogas **Apply** nospiešanas un paliek spēkā visās ainās arī pēc spēles aizvēršanas.
<img width="1286" height="744" alt="image" src="https://github.com/user-attachments/assets/fd4d7bdd-d955-4851-b701-4081861fdd28" />

- **Spēles gaita** tiek saglabāta automātiski katra gājiena sākumā, kā arī izejot no spēles caur pauzes izvēlni vai aizverot spēli.
- Ja no pauzes izvēlnes atver **Settings** vai **Leaderboard**, poga **Back** atgriež atpakaļ spēlē tieši tur, kur palika.
- Tēla izvēles logā poga **Continue** ļauj turpināt saglabāto spēli. Tā ir redzama tikai tad, ja saglabāta spēle eksistē.
- Kad spēle beidzas ar uzvaru, saglabātā spēle tiek izdzēsta.



Saglabātie faili atrodas `Application.persistentDataPath` mapē:

- `savegame.json` - nepabeigtā spēle
- `leaderboard.json` - sasniegumu tabula

Windows datorā tā parasti ir `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Board_game`.

