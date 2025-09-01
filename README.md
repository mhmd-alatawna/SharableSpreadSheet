# Safari Simulator (C#)

A concurrency-focused simulator where different animals arrive at lakes to drink—**simultaneously**—under realistic capacity and interaction rules. Each animal’s **arrival time** (when it wants to start drinking) and **drinking duration** are drawn from **normal (Gaussian) distributions**. The simulation runs indefinitely, visualizing which animals are currently drinking at each lake.

---

## Features

* **Three animal types:** Flamingo, Zebra, Hippopotamus
  Each differs in appearance (rendering), arrival distribution, and drinking duration distribution.
* **Rule-driven lake access:** Capacity constraints and species interaction rules determine who can drink where and when.
* **High-performance concurrency:** Carefully designed with semaphores, mutexes, and atomic operations to maximize throughput while avoiding race conditions and deadlocks.
* **Live visualization:** Animals are drawn on top of a lake while drinking.

---

## Lake Capacity Model

Each lake is a shared resource with multiple “spaces.” Animals consume space as follows:

* **Flamingo:** uses **1** space
* **Zebra:** uses **2** spaces
* **Hippopotamus:** uses **all** spaces (exclusive use)

> Treat each animal arrival as a **resource request**; a lake is a **resource with multiple copies** (units of capacity).

---

## Drinking Rules

1. **Flamingo adjacency:** A flamingo may only drink next to **another flamingo**.

   * If the lake is currently **empty**, a flamingo may enter anyway.
2. **Hippopotamus exclusivity:** When a hippopotamus arrives, **all animals instantly leave** that lake.

   * While the hippopotamus is drinking, **no other animals may enter**.
   * After it finishes, normal access rules resume.

---

## Concurrency & Design

* **Goal:** Allow as much **simultaneous** drinking as possible without violating rules.
* **Primitives:** The system uses **semaphores**/**mutexes** and **atomic operations** to coordinate access.
* **Lock strategy:** Locks are **fine-grained** and held **only when necessary** (e.g., to update lake state, enforce hippo exclusivity, or check flamingo adjacency), rather than a single global lock that would serialize everything.
* **Stability:** Input handling and control paths are designed so the simulator **exits safely** and frees resources even under unexpected errors.

---

## How the Simulation Works

* **Animal generation:** For each species, arrivals are generated indefinitely.

  * **Arrival Time:** Drawn from a normal distribution; determines when an animal attempts to start drinking.
  * **Drinking Time:** Drawn from a normal distribution; determines how long the animal occupies capacity.
* **Admission logic:** On arrival, an animal requests capacity from a lake.

  * The simulator enforces **capacity**, **adjacency**, and **exclusivity** rules atomically.
  * If rules permit, the animal is rendered on the chosen lake for the duration of its drink.
* **Run-forever:** The process repeats without end (stop the program manually when done).

---

## Configuration

* **Distributions:** Means/standard deviations for **arrival times** and **drinking durations** are defined in code (and can be extracted to config if desired).
* **Lakes & capacity:** Number of lakes and per-lake capacity can also be parameterized.
* **Rendering:** Each species has a distinct visual representation; adjust drawing assets/styles as needed.

---

## Extending the Simulator

* **New species:** Add a species with its own capacity usage, arrival/drink distributions, and rendering.
* **Alternative rules:** Replace adjacency/exclusivity policies (e.g., allow zebras beside flamingos) by updating the admission checks.
* **Schedulers:** Experiment with different scheduling strategies (e.g., fair queueing across lakes).

---

## Notes

* **Correctness over global locking:** The design intentionally **avoids a single global lock**, favoring local synchronization to keep high concurrency without violating rules.
* **Race-free state updates:** All mutations to lake state (occupancy, current species set, hippo lock) are protected.

---
