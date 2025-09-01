using System.Runtime.InteropServices;

namespace Safari
{
    public partial class Form1 : Form
    {
        private Manager manager; // Initialize with 3 lakes
        private List<(int X, int Y)> lakePositions;
        private List<Panel> lakePanels;
        private int imageSize = -1;
        private Panel world;
        private List<List<Pair>> previousAnimals ;
        private int[] drawnUnits;
        private int[] animalCount;

        public Form1()
        {
            InitializeComponent();
            manager = new Manager(3);
            manager.start();
            previousAnimals = new List<List<Pair>>() ;
            for(int i = 0; i < manager.getLakeCount(); i++)
            {
                previousAnimals.Add(new List<Pair>());
            }
            drawnUnits = new int[manager.getLakeCount()];
            animalCount = new int[manager.getLakeCount()];
            for (int i = 0; i < drawnUnits.Length; i++)
            {
                drawnUnits[i] = 0;
                animalCount[i] = 0;
            }


            Panel canvas = new Panel();
            canvas.Dock = DockStyle.Fill;
            this.Controls.Add(canvas);


            world = new Panel();
            world.Dock = DockStyle.Fill;
            world.BackgroundImage = Image.FromFile("background.jpg");
            world.BackgroundImageLayout = ImageLayout.Tile; // or Stretch, Zoom, etc.
            world.Resize += panel1_Resize;
            canvas.Controls.Add(world);
            

            lakePositions = AddLakeImagesToScrollablePanel(manager.getLakeCount(), world);

           

            System.Windows.Forms.Timer updateTimer = new System.Windows.Forms.Timer();
            updateTimer.Interval = 1000;
            updateTimer.Tick += (s, e) =>
            {
                List<Animal[]> animals = manager.getAnimals();
                List<List<Animal>> noDup = new List<List<Animal>>();
                for(int i = 0; i < animals.Count; i++)
                {
                    noDup.Add(new List<Animal>());
                    HashSet<int> seenNumbers = new HashSet<int>();
                    foreach (Animal animal in animals[i])
                    {
                        if (animal != null && !seenNumbers.Contains(animal.number))
                        {
                            seenNumbers.Add(animal.number);
                            noDup[i].Add(animal);
                        }
                    }
                }
                UpdateAnimals(noDup);
            };
            updateTimer.Start();
        }

        private List<(int X, int Y)> AddLakeImagesToScrollablePanel(int lakeCount, Panel canvas)
        {
            int lakesPerRow = 2; // Number of lakes per row
            List<(int X, int Y)> lakePositions = new List<(int X, int Y)>();
            lakePanels = new List<Panel>();
            Image lakeImage = Image.FromFile("lake.png");

            int panelWidth = canvas.ClientSize.Width;
            if (panelWidth == 0) panelWidth = this.ClientSize.Width; // fallback if not yet rendered

            int panelHeight = canvas.ClientSize.Height;
            if (panelHeight == 0) panelHeight = this.ClientSize.Height; // fallback if not yet rendered

            int imageWidth = (int) (panelWidth / (lakesPerRow + (lakesPerRow + 1) * 0.5));
            int imageHeight = imageWidth;
            int horizantalSpacing = (int) (imageWidth * 0.5); // Space between images
            imageSize = imageWidth; // Store the image size for future reference

            int rowCount = (int)(lakeCount / lakesPerRow);
            if(lakeCount % lakesPerRow != 0) rowCount++; // Adjust row count if not evenly divisible

            int verticalSpacing = (int)((panelHeight - imageHeight * rowCount) / (rowCount + 1)); // Space between images

            //canvas.AutoScrollMinSize = new Size(panelWidth, Math.Max(imageHeight * ((lakeCount / lakesPerRow) * 2 + 1) , panelHeight));

            for (int i = 0; i < lakeCount; i++)
            {
                int row = i / lakesPerRow;
                int col = i % lakesPerRow;

                Panel pb = new Panel
                {
                    BackgroundImage = lakeImage,
                    BackgroundImageLayout = ImageLayout.Zoom,
                    Width = imageWidth,
                    Height = imageHeight,
                    Left = horizantalSpacing + col * (imageWidth + horizantalSpacing),
                    Top = verticalSpacing + row * (imageHeight + verticalSpacing)
                };
                pb.BackColor = Color.Transparent;  // Ensure the background of PictureBox is transparent
                canvas.Controls.Add(pb);
                pb.BringToFront();
                int x = horizantalSpacing + col * (imageWidth + horizantalSpacing);
                int y = verticalSpacing + row * (imageHeight + verticalSpacing);
                lakePositions.Add((x, y));
                lakePanels.Add(pb); // Store the panel for future reference
            }
            return lakePositions;
        }

        private void panel1_Resize(object sender, EventArgs e)
        {
            int currentWidth = world.Width;
            int currentHeight = world.Height;
            world.Controls.Clear(); // Clear existing controls to redraw
            lakePositions = AddLakeImagesToScrollablePanel(manager.getLakeCount(), world);
        }

        private void UpdateAnimals(List<List<Animal>> animalLists)
        {
            //assumes that animalLists are the same dimentions as the pairs list
            for(int i = 0; i < animalLists.Count; i++)
            {
                List<Pair> toRemove = new List<Pair>();
                for (int j = 0; j < previousAnimals[i].Count; j++)
                {
                    if (!doesContain(animalLists[i], previousAnimals[i][j].animal.number))
                    {
                        previousAnimals[i][j].removePic(lakePanels[i]);
                        toRemove.Add(previousAnimals[i][j]);
                    }
                }
                for (int j = 0; j < toRemove.Count; j++)
                    previousAnimals[i].Remove(toRemove[j]); // Remove the pairs that were removed

                for (int j = 0;  j < animalLists[i].Count; j++)
                {
                    if (!doesContain(previousAnimals[i], animalLists[i][j].number))
                    {
                        Pair toAdd = new Pair(null, animalLists[i][j]);
                        previousAnimals[i].Add(toAdd);
                        toAdd.draw(i, j, lakePositions, manager.getLakeSize(i), imageSize, lakePanels[i] , drawnUnits , animalCount); // Draw the new animal
                    }
                }
            }
        }

        private bool doesContain(List<Pair> pairs , int num)
        {
            foreach (Pair pair in pairs)
            {
                if (pair.animal.number == num)
                {
                    return true;
                }
            }
            return false;
        }

        private bool doesContain(List<Animal> animals, int num)
        {
            foreach (Animal animal in animals)
            {
                if (animal.number == num)
                {
                    return true;
                }
            }
            return false;
        }

    }

    public class Pair
    {
        public PictureBox pictureBox;
        public Animal animal;
        private int[] drawnAnimalsCount;
        private int[] animalCount;
        int lake;
        int factor;

        public Pair(PictureBox pictureBox, Animal animal)
        {
            this.pictureBox = pictureBox;
            this.animal = animal;
        }

        public void draw(int lake, int slotNum, List<(int X, int Y)> lakePositions, int lakeSize , int lakePictureSize , Panel world , int[] drawnAnimalsCount , int[] animalCount)
        {
            if (animal == null)
                return;
            this.drawnAnimalsCount = drawnAnimalsCount;
            this.animalCount = animalCount;
            this.lake = lake;
            int factor = 1;
            Image toAdd = Image.FromFile("flamingo.png"); 
            if (animal.id == 1)
            {
                factor = lakeSize;
                toAdd = Image.FromFile("hippo.png");
            }
            else if (animal.id == 2){
                factor = 2;
                toAdd = Image.FromFile("zebra.png");
            }



            double spacingPercentage = 0.1;
            int unit = lakePictureSize / (lakeSize + (int)((lakeSize - 1) * spacingPercentage));
            int spacing = (int) (spacingPercentage * unit) ;
            int left = 0 + drawnAnimalsCount[lake] * (unit) + animalCount[lake] * spacing;
            int top = 0 ;
            drawnAnimalsCount[lake] += factor; // Increment the count of drawn animals in this lake
            animalCount[lake]++;
            PictureBox pb = new PictureBox
            {
                Image = toAdd,
                SizeMode = PictureBoxSizeMode.Zoom,
                Width = unit * factor + spacing * (factor - 1),
                Height = lakePictureSize,
                Left = left,
                Top = top,
                BackColor = Color.Transparent
            };
            world.Controls.Add(pb);
            pb.BringToFront();
            this.pictureBox = pb;
            this.factor = factor;
        }
        public bool isTheSame(Animal animal)
        {
            if (this.animal == null)
                return false;
            if(animal == null)
                return false;
            return this.animal.number == animal.number;
        }

        public bool removePic(Panel world)
        {
            bool r = false;
            if (pictureBox != null)
            {
                world.Controls.Remove(pictureBox);
                drawnAnimalsCount[lake] -= factor;
                animalCount[lake]--;
                pictureBox.Dispose();
                pictureBox = null;
                r = true;
            }
            animal = null;
            return r;
        }
    }
}
