using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Safari
{

    public abstract class Animal
    {
        protected static int increamental = 0;
        public int drinkTime;
        public int arrivalTime;
        public String name;
        public int id;
        public int number;

        public double nextGaussian(double mean = 0, double stdDev = 1)
        {
            Random rand = new Random();
            // Generate two uniform random numbers in (0,1)
            double u1 = 1.0 - rand.NextDouble(); // Avoid 0
            double u2 = 1.0 - rand.NextDouble();

            // Box-Muller transform
            double randStdNormal = Math.Sqrt(-2.0 * Math.Log(u1)) *
                                   Math.Sin(2.0 * Math.PI * u2);

            // Scale and shift
            return mean + stdDev * randStdNormal;
        }
    }

    class Hippopotamus : Animal
    {
        public Hippopotamus()
        {
            this.arrivalTime = Math.Max(0, (int)(nextGaussian(10, 1) * 1000));
            this.drinkTime = Math.Max(0, (int)(nextGaussian(5, 1) * 1000));
            this.name = "hippopotamus";
            this.id = 1;
            this.number = increamental;
            increamental++;
        }
    }

    class Zebra : Animal
    {
        public Zebra()
        {
            this.arrivalTime = Math.Max(0, (int)(nextGaussian(3, 1) * 1000));
            this.drinkTime = Math.Max(0, (int)(nextGaussian(5, 1) * 1000));
            this.name = "zebra";
            this.id = 2;
            this.number = increamental;
            increamental++;
        }
    }

    class Flamingo : Animal
    {
        public Flamingo()
        {
            this.arrivalTime = Math.Max(0, (int)(nextGaussian(2, 1) * 1000));
            this.drinkTime = Math.Max(0, (int)(nextGaussian(3.5, 1) * 1000));
            this.name = "flamingo";
            this.id = 3;
            this.number = increamental;
            increamental++;
        }
    }

    class Lake
    {
        public Animal[] slots;
        public Mutex mutex;
        public int flamingoCount;
        public int zebraCount;
        private ConcurrentQueue<Animal> animalQueue;

        public Lake(int num)
        {
            slots = new Animal[num];
            flamingoCount = 0;
            zebraCount = 0;
            mutex = new Mutex();
            animalQueue = new ConcurrentQueue<Animal>();
        }

        public void addToQueue(Animal animal)
        {
            animalQueue.Enqueue(animal);
        }
        public void activate()
        {
            new Thread(() =>
            {
                while (true)
                {
                    if (animalQueue.Count > 0)
                    {
                        animalQueue.TryPeek(out Animal animal);
                        bool result = false;
                        if (animal.id == 1)
                            result = addHippopotamus((Hippopotamus)animal);
                        else if (animal.id == 2)
                            result = addZebra((Zebra)animal);
                        else if (animal.id == 3)
                            result = addFlamingo((Flamingo)animal);
                        if (result)
                        {
                            animalQueue.TryDequeue(out Animal animal2);
                        }
                    }
                }
            }).Start();
        }


        public bool addHippopotamus(Hippopotamus animal)
        {
            mutex.WaitOne();
            if (slots[0] != null && slots[0].id == 1)
            {
                mutex.ReleaseMutex();
                return false;
            }
            for (int i = 0; i < slots.Length; i++)
                slots[i] = animal;
            Helper3 helper = new Helper3(slots, mutex, animal);
            Thread thread = new Thread(helper.hippoFunc);
            thread.Start();
            mutex.ReleaseMutex();
            return true;
        }

        public bool addZebra(Zebra animal)
        {
            mutex.WaitOne();
            if (zebraCount >= 5)
            {
                mutex.ReleaseMutex();
                return false;
            }
            int firstIndex = -1;
            int secondIndex = -1;
            for (int i = 0; i < slots.Length; i++)
            {
                int toCheck = i + 1;
                if (toCheck >= slots.Length)
                    toCheck = 0;
                if (slots[i] == null && slots[toCheck] == null)
                {
                    firstIndex = i;
                    secondIndex = toCheck;
                    break;
                }
            }
            if (firstIndex == -1)
            {
                mutex.ReleaseMutex();
                return false;
            }
            zebraCount++;
            slots[firstIndex] = animal;
            slots[secondIndex] = animal;

            Helper2 helper = new Helper2(firstIndex, secondIndex, slots, mutex, animal, this);
            Thread thread = new Thread(helper.zebraFunc);
            thread.Start();
            mutex.ReleaseMutex();
            return true;
        }

        public bool addFlamingo(Flamingo animal)
        {
            mutex.WaitOne();
            if (flamingoCount >= 10)
            {
                mutex.ReleaseMutex();
                return false;
            }
            int index = -1;
            int emptySlot = -1;
            bool isThereAFlamingo = false;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null && slots[i].id == 3)
                {
                    isThereAFlamingo = true;
                    int toCheck = i + 1;
                    if (toCheck >= slots.Length)
                        toCheck = 0;
                    if (slots[toCheck] == null)
                    {
                        index = toCheck;
                        break;
                    }

                    toCheck = i - 1;
                    if (toCheck < 0)
                        toCheck = slots.Length - 1;
                    if (slots[toCheck] == null)
                    {
                        index = toCheck;
                        break;
                    }
                }
                else if (slots[i] == null)
                    emptySlot = i;
            }
            if (emptySlot == -1)
            {
                mutex.ReleaseMutex();
                return false;
            }
            if (isThereAFlamingo && index == -1)
            { //if index is not 0 then there is a flamengo
                mutex.ReleaseMutex();
                return false;
            }
            if (index == -1)
                index = emptySlot;
            flamingoCount++;
            slots[index] = animal;
            Helper1 helper = new Helper1(index, slots, mutex, animal, this);
            Thread thread = new Thread(helper.flamingoFunc);
            thread.Start();
            mutex.ReleaseMutex();
            return true;
        }

        public Animal[] getSlotsCopy()
        {
            Animal[] copy = new Animal[slots.Length];
            mutex.WaitOne();
            for (int i = 0; i < slots.Length; i++)
            {
                copy[i] = slots[i];
            }
            mutex.ReleaseMutex();
            return copy;
        }
    }

    class Spawner
    {
        public ConcurrentQueue<Hippopotamus> hippoQueue;
        public ConcurrentQueue<Zebra> zebraQueue;
        public ConcurrentQueue<Flamingo> flamingoQueue;

        public Spawner()
        {
            hippoQueue = new ConcurrentQueue<Hippopotamus>();
            zebraQueue = new ConcurrentQueue<Zebra>();
            flamingoQueue = new ConcurrentQueue<Flamingo>();
        }
        public void start()
        {
            Thread thread1 = new Thread(() =>
            {
                while (true)
                {
                    Hippopotamus h = new Hippopotamus();
                    Thread.Sleep(h.arrivalTime);
                    hippoQueue.Enqueue(h);
                }
            });

            Thread thread2 = new Thread(() =>
            {
                while (true)
                {
                    Zebra h = new Zebra();
                    Thread.Sleep(h.arrivalTime);
                    zebraQueue.Enqueue(h);
                }
            });

            Thread thread3 = new Thread(() =>
            {
                while (true)
                {
                    Flamingo h = new Flamingo();
                    Thread.Sleep(h.arrivalTime);
                    flamingoQueue.Enqueue(h);
                }
            });

            thread1.Start();
            thread2.Start();
            thread3.Start();
        }
    }

    class Manager
    {
        Spawner spawner;
        List<Lake> lakes;

        public Manager(int numOfLakes)
        {
            spawner = new Spawner();
            lakes = new List<Lake>(numOfLakes);
            Lake lake1 = new Lake(5);
            Lake lake2 = new Lake(7);
            Lake lake3 = new Lake(10);
            lakes.Add(lake1);
            lakes.Add(lake2);
            lakes.Add(lake3);
        }
        public List<Animal[]> getAnimals()
        {
            List<Animal[]> animals = new List<Animal[]>();
            for (int i = 0; i < lakes.Count; i++)
            {
                animals.Add(lakes[i].getSlotsCopy());
            }
            return animals;
        }
        public void start()
        {
            new Thread(() => {
                spawner.start();
                for(int i = 0; i < lakes.Count; i ++)
                    lakes[i].activate();
                while (true)
                {
                    int pick = new Random().Next(0, lakes.Count);
                    if (spawner.hippoQueue.Count > 0)
                    {
                        spawner.hippoQueue.TryDequeue(out Hippopotamus hippopotamus);
                        lakes[pick].addToQueue(hippopotamus);
                    }
                    if (spawner.zebraQueue.Count > 0)
                    {
                        spawner.zebraQueue.TryDequeue(out Zebra zebra);
                        lakes[pick].addToQueue(zebra);
                    }
                    if (spawner.flamingoQueue.Count > 0)
                    {
                        spawner.flamingoQueue.TryDequeue(out Flamingo flamingo);
                        lakes[pick].addToQueue(flamingo);
                    }
                    
                }
            }).Start();
        }

        public int getLakeCount()
        {
            return lakes.Count;
        }

        public int getLakeSize(int k)
        {
            return lakes[k].slots.Length;
        }


    }

    class Helper1
    {
        int index;
        Animal animal;
        Animal[] slots;
        Mutex mutex;
        int number;
        Lake lake;
        public Helper1(int index, Animal[] slots, Mutex mutex, Animal animal, Lake lake)
        {
            this.index = index;
            this.animal = animal;
            this.slots = slots;
            this.mutex = mutex;
            this.number = animal.number;
            this.lake = lake;
        }

        public void flamingoFunc()
        {
            Thread.Sleep(animal.drinkTime);
            mutex.WaitOne();
            if (slots[index] != null && slots[index].number == this.number)
                slots[index] = null;
            lake.flamingoCount--;
            mutex.ReleaseMutex();
        }
    }

    class Helper2
    {
        int firstIndex;
        int secondIndex;
        Animal[] slots;
        Mutex mutex;
        Animal animal;
        int number;
        Lake lake;
        public Helper2(int firstIndex, int secondIndex, Animal[] slots, Mutex mutex, Animal animal, Lake lake)
        {
            this.firstIndex = firstIndex;
            this.secondIndex = secondIndex;
            this.slots = slots;
            this.mutex = mutex;
            this.animal = animal;
            this.number = animal.number;
            this.lake = lake;
        }
        public void zebraFunc()
        {
            Thread.Sleep(animal.drinkTime);
            mutex.WaitOne();
            if (slots[firstIndex] != null && slots[firstIndex].number == this.number)
            {
                slots[firstIndex] = null;
                slots[secondIndex] = null;
            }
            lake.zebraCount--;
            mutex.ReleaseMutex();
        }
    }


    class Helper3
    {
        Animal animal;
        Animal[] slots;
        Mutex mutex;
        public Helper3(Animal[] slots, Mutex mutex, Animal animal)
        {
            this.animal = animal;
            this.slots = slots;
            this.mutex = mutex;
        }

        public void hippoFunc()
        {
            Thread.Sleep(animal.drinkTime);
            mutex.WaitOne();
            for (int i = 0; i < slots.Length; i++)
                slots[i] = null;
            mutex.ReleaseMutex();
        }
    }
}
