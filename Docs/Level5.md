# Level5 — kolejka kopalniana

Uruchom scenę `Assets/031/Scenes/Levels/Level5.unity` albo użyj celu `Level5#LeftEntrance` w akcji `LoadSceneAt`. Podejdź do wagonika i naciśnij **E** na ziemi. **Spacja** zamyka dialog i służy do skoku podczas jazdy. Przytrzymanie daje wyższy skok.

## Budowa trasy

W oknie Tile Palette wybierz **Mine Railway**. Użyj siatki `Mine Railway` z Level5. Jej przesunięcie Y o −0,5 wyrównuje szynę z powierzchnią peronu.

- Na **Rails** maluj pojedynczym pędzlem. **Rail** to prosty odcinek. **Climb** zaczyna się na wysokości prostej i kończy o jedno pole wyżej. **Descent** umieść o jedno pole niżej od poprzedniej prostej. Kolejną prostą umieść w tym samym rzędzie co Descent.
- Przykładowy podjazd i zjazd zajmuje pięć kolejnych kolumn. Ułóż Rail, Climb, Rail, Descent, Rail w rzędach odpowiednio 0, 0, 1, 0, 0.
- **Supports** służy do malowania podpór. Cap to belka pod szyną, Trestle to słup, BraceUp i BraceDown to ukośne stężenia. Beacon oznacza lampę. Te kafelki nie mają kolizji.
- Zachowaj warstwę fizyki Ground na Rails. Kształty kolizji szyn są zapisane w sprite’ach. Wagonik wykrywa powierzchnię pod kołami promieniami, więc pod przejazdem nie umieszczaj dodatkowej niewidzialnej podłogi.

Ukośne deski BraceUp i BraceDown sięgają od słupa w malowanym polu do słupa w następnym polu po prawej. Zakończ rząd pionową podporą Trestle. Krótszy słup Half Trestle ma 11 pikseli wysokości.

| Kafelek na Rails | Supports w tym samym polu | Supports o pole niżej |
|---|---|---|
| Rail | puste | Cap |
| Climb | Climb Post | Trestle |
| Descent | Descent Post | Trestle |
| Broken Rail Right (przed luką) | puste | Broken Cap Right |
| Broken Rail Left (za luką) | puste | Broken Cap Left |

Na skosach belka biegnie wzdłuż szyny i jest już częścią grafiki toru. Końcówki mają taki sam collider jak prosta szyna.

## Kamera

Na obiekcie Minecart ride ustaw Ride View Scale (domyślnie 1,68 daje o 68% szerszy kadr niż na peronie) i Zoom Duration w sekundach. Oddalenie zaczyna się przy wsiadaniu. Panorama od początku uwzględnia najszerszy kadr, więc nie wymaga osobnego dostrajania przy zmianie tych parametrów.

## Przeszkody

Przeciągnij prefab z `Assets/031/Railway` na scenę. Ustaw środek podstawy na powierzchni szyny. Na prostym odcinku w Level5 wartość Y jest całkowita. Zostaw miejsce na rozpęd po checkpoincie i na lądowanie przed kolejną przeszkodą.

- **Rail Barrier** wymaga przeskoczenia.
- **Breakable Ore** można ominąć skokiem albo rozbić, lądując na nim kołami. Siłę odbicia reguluje Rebound Speed na Minecart ride. Po czasie Rebuild Delay ruda pojawia się ponownie.
- **Rockfall** ustaw w miejscu uderzenia. Height określa wysokość startu nad torem. Po Initial Delay najpierw sypią się drobne kamienie bez kolizji. Pebble Count reguluje ich liczbę, a Warning Time czas do wypuszczenia głazu. Wartość 0 wyłącza ostrzeżenie. Fall Time określa czas spadania głazu. Po chybieniu głaz odbija się od szyny i spada dalej bez kolizji. Cooldown liczy się od trafienia lub odbicia do następnej serii. Metoda Drop() pozwala uruchomić serię wcześniej z UniversalTrigger. Aby sterować ręcznie, ustaw duże wartości Initial Delay i Cooldown.

Zderzenie z zaporą, bokiem rudy albo spadającym głazem zabiera serce i uruchamia powrót do checkpointu. Przeszkody działają podczas jazdy.

## Powroty i regulacja

Skopiuj obiekt z grupy **Checkpoints** i przenieś go nad środek prostego odcinka. Sprawdź, czy argument wywołania `SetDamageResetPointFromTrigger` wskazuje kopię triggera. Zostaw kilka pól rozbiegu przed luką. Lampę przenieś razem z punktem. Pełne odrodzenie przywraca liska na peron i ustawia wagonik na starcie.

Na **Minecart ride** dostosujesz prędkość, siłę skoku, grawitację i wysokość utraty życia (Fall Limit w układzie świata). Przy wydłużaniu trasy zwiększ End X na **Mine**, żeby rozłożyć paralaksę na całą długość.

## Finał trasy

Ostatni checkpoint (X = 152,72) oprócz zapisu punktu powrotu wywołuje `MinecartLaunch.Arm` i od tej chwili wagonik jedzie sam. Kopiując checkpointy na wcześniejsze odcinki, użyj jednego z tych bez akcji `Arm`.

Tor kończy się przy X = 165. Wagonik opada na środek **Geyser Wide** (X = 168,5). Na **Geyser landing** ustawisz opóźnienia pytajnika, drgań i erupcji. Jeśli przenosisz gejzer, przesuń też oba triggery. **Geyser exit** musi pozostać w zasięgu strumienia i prowadzi do `Level6#Geyser`.

W Level6 wagonik wylatuje zza krawędzi krateru, zjeżdża po skalnym zboczu i traci oba koła przy uderzeniu w płot. Po lądowaniu na dolnej półce lisek odzyskuje sterowanie i oba punkty powrotu zostają ustawione na tej półce.
