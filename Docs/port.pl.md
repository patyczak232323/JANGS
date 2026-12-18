# Układ PORT: rozmowa z prawdziwymi programami przez TCP

*In English: [port.md](port.md)*

Układ PORT łączy obwód z programami działającymi na tym samym komputerze. Dopóki otwarty jest obwód z układem PORT, Sandwired nasłuchuje połączeń TCP na `127.0.0.1` pod numerem portu ustawionym w układzie. Każdy program, który potrafi otworzyć połączenie TCP (Python, terminal, Twój emulator albo asembler), może się połączyć i wymieniać z obwodem zwykłe bajty. Nie ma żadnego protokołu: jeden bajt wysłany przez obwód to jeden bajt odebrany przez program, i odwrotnie.

PORT jest w kolekcji BASIC. Działa w wersjach na Windowsa, Linuksa i Androida. W wersji w przeglądarce nic nie robi, bo strona internetowa nie może nasłuchiwać połączeń.

## Numer portu

Kliknij układ prawym przyciskiem i wybierz **Edytuj**. Na start numer to 5050, a można ustawić dowolny od 1024 do 65535 (niższe należą do systemu). Gdy układ jest zaznaczony, panel szczegółów po prawej pokazuje stan portu: czeka na program, ile programów jest połączonych, albo że numer zajmuje już inny program. W tym ostatnim przypadku Sandwired próbuje co sekundę i otwiera port, gdy tylko numer się zwolni.

Połączyć się mogą tylko programy z tego samego komputera: port jest otwierany na `127.0.0.1`, nigdy w sieci.

## Piny

| Pin | Kierunek | Bity | Co robi |
|---|---|---|---|
| SEND | wejście | 8 | Bajt do wysłania. |
| WRITE | wejście | 1 | Przy narastającym zboczu CLOCK, gdy WRITE jest wysokie, bajt z SEND idzie do wszystkich połączonych programów. |
| READ | wejście | 1 | Przy narastającym zboczu CLOCK, gdy READ jest wysokie, bajt z DATA jest zdejmowany i DATA pokazuje następny. |
| CLOCK | wejście | 1 | WRITE i READ działają tylko na jego narastającym zboczu. |
| DATA | wyjście | 8 | Najstarszy bajt, który przyszedł i nie został jeszcze zdjęty. |
| READY | wyjście | 1 | Wysokie, gdy na DATA jest bajt. |
| CONNECTED | wyjście | 1 | Wysokie, gdy połączony jest co najmniej jeden program. |

Obwód zwykle czyta tak: czeka, aż READY będzie wysokie, używa DATA, a przy następnym zboczu zegara podaje impuls na READ. Wysyłanie wygląda tak samo z WRITE: bajt na SEND i WRITE wysokie przez jedno zbocze zegara.

## Jak płyną bajty

- **Z programów do obwodu.** Przychodzące bajty czekają w kolejce, aż obwód zdejmie je przez READ, w kolejności przyjścia. Bajty od kilku programów trafiają do jednej kolejki. Kolejka mieści do 64 KiB; program, który wysyła szybciej, niż obwód czyta, zostaje po prostu wstrzymany przez TCP.
- **Z obwodu do programów.** Każdy bajt wysłany przez WRITE trafia do wszystkich połączonych programów. Na program, który nie czyta, czeka do 1 MiB; ponad to najstarsze bajty przepadają. Gdy żaden program nie jest połączony, wysłane bajty giną.
- **Kilka układów PORT z tym samym numerem** dzieli jeden port: pokazują ten sam bajt na DATA, a bajt zdjęty przez jeden z nich znika dla wszystkich.
- Symulacja nigdy nie czeka na sieć: układ patrzy tylko na kolejki, więc wolny albo nieobecny program nie zatrzyma obwodu.
- Port otwiera się razem z obwodem i zamyka, gdy obwód zostaje zamknięty albo gdy zmieni się numer w układzie.

## Jak to wypróbować

Najszybciej w terminalu:

```bash
nc 127.0.0.1 5050        # Linux i macOS
```

To, co wpiszesz, trafia do obwodu po naciśnięciu Enter (razem z bajtem nowej linii, 10), a to, co obwód wyśle, pojawia się na ekranie.

W Pythonie:

```python
import socket

port = socket.create_connection(("127.0.0.1", 5050))
port.sendall(b"hello")       # pięć bajtów do kolejki obwodu
print(port.recv(100))        # bajty, które obwód już wysłał
port.close()
```

Prosty test echa: połącz DATA z SEND, READY z WRITE i z READ, a układ CLOCK z wejściem CLOCK. Każde zbocze zegara odsyła wtedy bajt, który przyszedł, i zdejmuje następny, więc wszystko, co wpiszesz w `nc`, wraca do Ciebie.

## Pomysły

- Terminal dla komputera zbudowanego w Sandwired: bajty z klawiatury na wejście, znaki na wyjście.
- Debuger albo podgląd pamięci napisany w Pythonie, który rozmawia z Twoim procesorem.
- Połączenie dwóch okien Sandwired (albo dwóch obwodów) przez mały program pośredniczący.
- Podawanie danych testowych do obwodu i sprawdzanie jego odpowiedzi skryptem.

## Dla programistów

Działanie układu jest w `Assets/Scripts/Simulation/PortChip.cs`, część TCP w `Assets/Scripts/Simulation/PortHub.cs`, a testy w `Tools/EngineTests/Tests/PortChipTests.cs`.
