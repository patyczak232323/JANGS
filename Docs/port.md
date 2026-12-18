# The PORT chip: talking to real programs over TCP

*Po polsku: [port.pl.md](port.pl.md)*

A PORT chip connects a circuit to programs running on the same computer. While a circuit with a PORT chip is open, Sandwired listens for TCP connections on `127.0.0.1` at the chip's port number. Any program that can open a TCP connection (Python, a terminal, your own emulator or assembler) can connect and exchange plain bytes with the circuit. There is no protocol on top: one byte the circuit sends is one byte the program receives, and the other way round.

PORT is in the BASIC collection. It works in the Windows, Linux and Android versions. In the browser version it does nothing, because a web page cannot listen for connections.

## Setting the port number

Right-click the chip and choose **Edit**. The number starts at 5050 and can be anything from 1024 to 65535 (lower numbers belong to the system). With the chip selected, the DETAILS panel on the right shows how the port is doing: waiting for a program, how many programs are connected, or that another program already uses the number. In the last case Sandwired keeps trying every second and opens the port as soon as the number is free.

Only programs on the same computer can connect: the port is opened on `127.0.0.1`, never on the network.

## Pins

| Pin | Direction | Bits | What it does |
|---|---|---|---|
| SEND | in | 8 | The byte to send. |
| WRITE | in | 1 | On a rising edge of CLOCK with WRITE high, the byte on SEND goes to every connected program. |
| READ | in | 1 | On a rising edge of CLOCK with READ high, the byte shown on DATA is taken, and DATA shows the next one. |
| CLOCK | in | 1 | WRITE and READ act on its rising edge only. |
| DATA | out | 8 | The oldest byte that has arrived and has not been taken yet. |
| READY | out | 1 | High while there is a byte on DATA. |
| CONNECTED | out | 1 | High while at least one program is connected. |

A circuit usually reads like this: wait until READY is high, use DATA, then pulse READ on the next clock edge. Sending is the same with WRITE: put the byte on SEND and raise WRITE for one clock edge.

## How bytes travel

- **From programs to the circuit.** Bytes that arrive wait in a queue until the circuit takes them with READ, in the order they arrived. Bytes from several connected programs share one queue. The queue holds up to 64 KiB; a program that sends faster than the circuit reads is simply made to wait by TCP.
- **From the circuit to programs.** Every byte sent with WRITE goes to all connected programs. Up to 1 MiB waits for a program that is not reading; past that the oldest bytes are dropped. If no program is connected, sent bytes are lost.
- **Several PORT chips with the same number** share one port: they show the same byte on DATA, and a byte taken by one of them is gone for all.
- The simulation never waits for the network: the chip only looks at the queues, so a slow or missing program cannot freeze the circuit.
- The port opens when the circuit is opened and closes when it is closed, or when the chip's number changes.

## Trying it out

The quickest test is a terminal:

```bash
nc 127.0.0.1 5050        # Linux and macOS
```

Whatever you type is sent to the circuit when you press Enter (including the newline byte, 10), and whatever the circuit sends is printed.

In Python:

```python
import socket

port = socket.create_connection(("127.0.0.1", 5050))
port.sendall(b"hello")       # five bytes into the circuit's queue
print(port.recv(100))        # bytes the circuit has sent so far
port.close()
```

A small echo test: connect DATA to SEND, READY to both WRITE and READ, and a CLOCK chip to CLOCK. Each clock edge then sends back the byte that came in and takes the next one, so everything you type in `nc` comes back to you.

## Ideas

- A terminal for a computer built in Sandwired: keyboard bytes in, characters out.
- A debugger or memory viewer written in Python that talks to your CPU.
- Linking two Sandwired windows (or two circuits) through a small relay program.
- Feeding test data to a circuit and checking its answers from a script.

## For developers

The chip's behaviour is in `Assets/Scripts/Simulation/PortChip.cs`, the TCP side in `Assets/Scripts/Simulation/PortHub.cs`, and the tests in `Tools/EngineTests/Tests/PortChipTests.cs`.
