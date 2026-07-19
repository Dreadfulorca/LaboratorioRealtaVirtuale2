# Automotive Purosangue - Digital Cluster

Prototipo di quadro strumenti digitale ispirato alla Ferrari Purosangue, realizzato con **Unity 6**, **Universal Render Pipeline**, **Unity UI**, **TextMesh Pro** e **Addressables**.

Il progetto simula il comportamento di un display automobilistico: velocità, regime motore, cambio, modalità di guida, accelerazioni sul G-Meter, inclinazione longitudinale, indicatori di direzione, limiti di velocità, avvisi e temi grafici giorno/notte.

> Progetto didattico e dimostrativo, non affiliato né approvato da Ferrari S.p.A. I marchi e i loghi presenti appartengono ai rispettivi proprietari.

## Obiettivo del progetto

L’obiettivo è mostrare come costruire un cluster automobilistico modulare separando:

- simulazione del veicolo;
- stato e logica applicativa;
- comunicazione tramite eventi;
- presentazione grafica;
- configurazione delle modalità di guida;
- gestione dinamica dei temi.

La UI non contiene la logica fisica del veicolo. Il servizio di simulazione produce i dati, li pubblica tramite EventBus e i widget aggiornano soltanto la propria rappresentazione grafica.

## Funzionalità principali

- Tachimetro con velocità massima simulata di **310 km/h**.
- Contagiri con minimo a **1700 rpm**, elevato a **2200 rpm** in SPORT ed ESC OFF.
- Barra progressiva per RPM e velocità.
- Selettore **P / R / N / D** e calcolo automatico di sette marce in modalità D.
- Blocco di sicurezza che impedisce l’inserimento di P o R sopra i 2 km/h.
- Modalità di guida **ICE**, **WET**, **COMFORT**, **SPORT** ed **ESC OFF**.
- Frenata e risposta di acceleratore, sterzo e RPM differenziate per modalità.
- Simulazione della perdita di aderenza in SPORT ed ESC OFF.
- Instabilità in frenata ad alta velocità con ESC OFF.
- G-Meter per accelerazione longitudinale e laterale.
- Inclinometro Pitch con influenza di salita e discesa sulla velocità.
- Indicatori di direzione e quattro frecce animati.
- Limite di velocità configurabile con avviso lampeggiante.
- Avviso RPM oltre soglia.
- Alert dedicati per attivazione ESC OFF e perdita di aderenza.
- Orologio aggiornato in tempo reale.
- Tema giorno Ferrari rosso/nero e tema notte blu-antracite.
- UI caricata dinamicamente tramite Addressables.

## Modalità di guida

Le modalità sono definite come asset `TerrainModeSO` in `Assets/Configs/Modes`.

Ogni asset configura:

- `modeName`;
- `accent`;
- `icon`;
- `throttleResponse`;
- `brakePower`;
- `steeringResponse`;
- `rpmResponse`;
- `stabilityAssist`;
- `escEnabled`.

La selezione delle modalità è gestita da `PanelModeController`, che associa i pulsanti della UI e i tasti `F1-F5` agli asset `TerrainModeSO`.

| Tasto | Modalità | Comportamento |
|---|---|---|
| `F1` | ICE | Acceleratore e sterzo progressivi, frenata più lunga ma stabile, assistenza elettronica massima. |
| `F2` | WET | Risposta attenuata e frenata leggermente meno efficiente, con stabilità elevata. |
| `F3` | COMFORT | Modalità predefinita, bilanciata per accelerazione, frenata e sterzo. |
| `F4` | SPORT | Accelerazione e frenata più potenti, sterzo più rapido, minimo a 2200 rpm e possibilità di perdita di aderenza. |
| `F5` | ESC OFF | Controlli elettronici disattivati, risposta aggressiva, minimo a 2200 rpm, maggiore rischio di slittamento e frenata instabile. |

Al cambio modalità viene pubblicato l’evento `TerrainModeChanged`, ricevuto dai componenti interessati come `VehicleDataService` e `ModeBadgeUpdater`.

### Perdita di aderenza

La perdita di aderenza non compare semplicemente premendo l’acceleratore. Viene valutata durante le sterzate ad alta velocità:

- in ESC OFF può iniziare da circa **90 km/h** con sterzata significativa;
- in SPORT può iniziare da circa **105 km/h** con una sterzata più marcata;
- tenere premuto l’acceleratore aumenta l’intensità dello slittamento;
- il G-Meter riceve oscillazioni laterali e longitudinali;
- una parte della spinta viene persa;
- compare l’alert `TRACTION LOSS`.

In ESC OFF, frenando sopra circa **75 km/h**, la minore assistenza elettronica introduce anche un’oscillazione laterale sul G-Meter.

## Comandi

### Guida

| Tasto | Azione |
|---|---|
| `Freccia su` | Acceleratore |
| `Freccia giù` | Freno |
| `Freccia sinistra` | Sterzo a sinistra |
| `Freccia destra` | Sterzo a destra |
| `P` | Parcheggio |
| `R` | Retromarcia |
| `N` | Folle |
| `D` | Marcia avanti |

La velocità massima in avanti è 310 km/h; in retromarcia è limitata a 30 km/h.

### Modalità e tema

| Tasto | Azione |
|---|---|
| `F1` | ICE |
| `F2` | WET |
| `F3` | COMFORT |
| `F4` | SPORT |
| `F5` | ESC OFF |
| `F6` | Alterna tema giorno/notte |

### Inclinazione Pitch

| Tasto | Azione |
|---|---|
| `K` | Simula una salita |
| `L` | Simula una discesa |

Il Pitch è limitato a ±30°. Quando i tasti vengono rilasciati, il valore torna gradualmente a zero. La pendenza modifica anche la dinamica del veicolo: una salita riduce l’accelerazione, mentre una discesa può far aumentare la velocità.

### Indicatori di direzione

| Tasto | Azione |
|---|---|
| `Z` | Freccia sinistra |
| `X` | Quattro frecce |
| `C` | Freccia destra |

Gli indicatori possono essere attivati anche cliccando i pulsanti presenti nel pannello superiore.

### Limite di velocità

| Tasto | Limite impostato |
|---|---|
| `1` | 30 km/h |
| `2` | 50 km/h |
| `3` | 70 km/h |
| `4` | 90 km/h |
| `5` | 110 km/h |
| `6` | 130 km/h |

Quando il limite viene superato, il relativo indicatore lampeggia in rosso.

## Componenti dell’interfaccia

### SpeedPanel

Mostra velocità, unità di misura, limite impostato, modalità attiva e barra di avanzamento. La barra viene riempita in proporzione al limite massimo di 310 km/h.

### RpmPanel

Mostra il regime motore, la soglia RED, la modalità attiva e la barra RPM. Oltre 4500 rpm viene attivato un avviso lampeggiante con isteresi per evitare cambi di stato troppo frequenti.

### ArrowGear

Contiene indicatori di direzione, quattro frecce, selettore PRND e numero della marcia automatica. In D vengono calcolate sette marce tramite soglie di salita e scalata con isteresi.

### GMeterPanel

Visualizza le accelerazioni laterali e longitudinali. Il punto centrale viene spostato in base al vettore `G`, applicando smoothing e limitazione entro il raggio utile del pannello.

### PitchPanel

Mostra l’inclinazione longitudinale tramite valore numerico, tacche e icona laterale del veicolo. Il dato viene inoltre utilizzato da `VehicleDataService` per modificare accelerazione e rallentamento.

### PanelMode

Permette di selezionare le cinque modalità di guida. Il prefab contiene `PanelModeController` e i `ModeButton`, responsabili della selezione di ICE, WET, COMFORT, SPORT ed ESC OFF.

## Architettura

### Avvio dell’applicazione

Il bootstrap non dipende da un GameObject inserito manualmente nella scena:

1. `Bootstrap.Run()` viene eseguito con `RuntimeInitializeOnLoadMethod` prima del caricamento della prima scena.
2. Il prefab Addressable `Kernel` viene istanziato.
3. `Kernel` registra EventBus, Broadcaster, servizio veicolo e servizio temi.
4. Addressables viene inizializzato.
5. Viene istanziato `UiRoot` e reso persistente con `DontDestroyOnLoad`.
6. `FeatureHost` carica e posiziona i pannelli UI.
7. `VehicleSimLoop` richiama `SimTick()` a ogni frame.

### Service Registry e Locator

I servizi vengono registrati una sola volta nel `ServiceRegistry`. I componenti possono recuperarli tramite `Locator` senza mantenere riferimenti diretti tra simulazione e widget.

Servizi principali:

- `IEventBus`: infrastruttura publish/subscribe;
- `IBroadcaster`: API tipizzata per pubblicare e ascoltare eventi;
- `IVehicleDataService`: stato e simulazione del veicolo;
- `IThemeService`: gestione tema giorno/notte.

### EventBus

`VehicleDataService` pubblica eventi come:

- `OnSpeedChanged`;
- `OnRpmChanged`;
- `OnGChanged`;
- `OnGearChanged`;
- `OnTractionLossChanged`.

`PanelModeController` pubblica invece `TerrainModeChanged` quando cambia la modalità di guida.

I controller UI si sottoscrivono soltanto agli eventi necessari. In questo modo è possibile sostituire la simulazione con una sorgente dati reale senza riscrivere l’interfaccia.

### Simulazione del veicolo

`VehicleDataService` gestisce:

- accelerazione, rilascio e frenata;
- limiti di velocità in D e R;
- calcolo RPM in marcia e in P/N;
- minimo differente per modalità;
- risposta a salita e discesa;
- sterzo e accelerazioni laterali;
- perdita di aderenza;
- instabilità in frenata con ESC disattivato;
- pubblicazione dei dati verso la UI.

Non viene usato un modello fisico completo con ruote o rigidbody: è una simulazione numerica orientata alla dimostrazione del cluster.

### ScriptableObject

Le modalità e i temi sono configurati tramite asset Unity:

- `Assets/Configs/Modes`: asset `TerrainModeSO` per ICE, WET, COMFORT, SPORT ed ESC OFF;
- `Assets/Configs/Themes`: palette giorno e notte.

Questo permette di modificare colori e comportamento senza cambiare il codice.

### Sistema dei temi

`ThemeService` conserva il tema corrente e notifica i listener. `ThemeApplier` assegna ai componenti uno slot semantico, ad esempio:

- sfondo;
- testo principale;
- testo secondario;
- accento;
- riempimento indicatore;
- sfondo indicatore;
- avviso.

La modalità notte usa pannelli blu-antracite, testi azzurro ghiaccio e barre blu/ciano; il rosso Ferrari rimane riservato a selezioni e avvisi importanti.

### Addressables

I pannelli principali non sono presenti direttamente nella scena. Vengono caricati tramite chiavi Addressables, tra cui:

- `Kernel`;
- `UiRoot`;
- `SpeedPanel`;
- `RpmPanel`;
- `GMeterPanel`;
- `PitchPanel`;
- `ArrowGear`;
- `PanelMode`.

`FeatureHost` si occupa del docking, delle dimensioni e dell’ordine grafico dei pannelli.

## Struttura del progetto

```text
Assets/
├── Application/        Bootstrap, Kernel, FeatureHost e loop di simulazione
├── Configs/
│   ├── Modes/          ScriptableObject delle modalità di guida
│   └── Themes/         Palette giorno e notte
├── Domain/             Interfacce e contratti del dominio veicolo
├── Infrastructure/     Implementazioni infrastrutturali
├── Resources/          Icone e risorse caricate tramite Resources.Load
├── Resources_moved/    Prefab UI utilizzati dagli Addressables
├── Scenes/             Scena Unity di ingresso
└── Scripts/
    └── MyGameFeatures/
        └── ClusterFeature/
            ├── Core/           Eventi, broadcaster e animazioni comuni
            ├── Data/           VehicleDataService
            ├── Modes/          TerrainModeSO, TerrainModeEvents e ModeBadgeUpdater
            ├── Theme/          Gestione temi
            └── Widgets/        Controller dei pannelli UI
```

Il namespace principale del codice applicativo è `Purosangue`.

## Requisiti

- Unity **6000.2.6f2** o versione compatibile della serie Unity 6.2;
- Universal Render Pipeline **17.2.0**;
- Addressables **2.7.4**;
- Input System **1.14.2**;
- Unity UI / UGUI **2.0.0**;
- TextMesh Pro;
- Windows consigliato per la build desktop attuale.

## Avvio nell’Editor

1. Aprire Unity Hub.
2. Selezionare **Add project from disk**.
3. Scegliere la cartella `Automotive-Purosangue` che contiene `Assets`, `Packages` e `ProjectSettings`.
4. Attendere l’importazione e la compilazione degli script.
5. Aprire `Assets/Scenes/entry.unity`.
6. In `Window > Asset Management > Addressables > Groups`, impostare `Play Mode Script` su **Use Asset Database** durante lo sviluppo.
7. Premere Play.

La UI viene creata a runtime. È quindi normale che la scena `entry` appaia quasi vuota prima di entrare in Play Mode.

## Creazione della build

1. Aprire `Assets/Scenes/entry.unity`.
2. Aggiungere e abilitare la scena nei Build Profiles di Unity.
3. Aprire `Window > Asset Management > Addressables > Groups`.
4. Eseguire `Build > New Build > Default Build Script`.
5. Aprire `File > Build Profiles`.
6. Selezionare Windows e creare la build.

Dopo modifiche a prefab o asset Addressable, rigenerare i contenuti Addressables prima della build finale. In Editor, con `Use Asset Database`, le modifiche agli asset vengono invece lette direttamente dal progetto.

## Personalizzazione

### Modificare una modalità di guida

Aprire uno degli asset in `Assets/Configs/Modes` e regolare:

- `throttleResponse`;
- `brakePower`;
- `steeringResponse`;
- `rpmResponse`;
- `stabilityAssist`;
- `escEnabled`.

Gli asset attualmente presenti sono:

- `IceMode.asset`;
- `WetMode.asset`;
- `ComfortMode.asset`;
- `SportMode.asset`;
- `EscOffMode.asset`.

### Modificare i colori

Aprire:

- `Assets/Configs/Themes/ThemeDay.asset`;
- `Assets/Configs/Themes/ThemeNight.asset`.

I componenti collegati tramite `ThemeApplier` aggiorneranno automaticamente il colore al cambio tema.

### Modificare il layout

Le dimensioni interne dei widget vengono gestite nei prefab. Posizionamento e docking complessivi sono applicati da `FeatureHost` durante il caricamento.

Per modificare un pannello:

1. aprire il prefab corrispondente;
2. modificare i suoi elementi fuori dal Play Mode;
3. salvare il prefab;
4. verificare il risultato in Game View.

## Limiti attuali

- La simulazione non utilizza dati CAN reali.
- Non è presente un modello fisico completo del veicolo.
- I valori sono pensati per mostrare il comportamento della UI, non per riprodurre dati ufficiali Ferrari.
- La scena e i pannelli dipendono dalla corretta configurazione degli Addressables.
- Le vecchie build devono essere rigenerate per includere le ultime modifiche a codice, prefab e asset.
