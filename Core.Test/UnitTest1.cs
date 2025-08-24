using System.Collections.Concurrent;

namespace Core.Test
{
    public class Tests
    {
        [SetUp]
        public void Setup()
        {
        }

        [Test]
        public void Test1()
        {
            var kernel = new MiniKernel();

            kernel.RegisterDevice(new USBStick());
            kernel.RegisterDevice(new Speaker());

            kernel.CreateMusicProcess("MusicPlayback", "USBStick", "Speaker");

            kernel.Boot();

            Assert.Pass();
        }
    }

    #region Shared Buffer
    class MusicBuffer
    {
        private BlockingCollection<string> buffer = new BlockingCollection<string>(1);

        public void Write(string data)
        {
            Console.WriteLine("[Buffer] Writing music data...");
            buffer.Add(data);
        }

        public string Read()
        {
            Console.WriteLine("[Buffer] Waiting for music data...");
            return buffer.Take();
        }
    }
    #endregion

    #region Device Interfaces
    interface IDevice
    {
        string Name { get; }
        void Initialize();
    }

    interface IReadableDevice : IDevice
    {
        void ReadFile(MusicBuffer buffer);
    }

    interface IPlayableDevice : IDevice
    {
        void Play(MusicBuffer buffer);
    }
    #endregion

    #region Devices
    class USBStick : IReadableDevice
    {
        public string Name => "USBStick";
        public void Initialize() => Console.WriteLine($"{Name} initialized.");

        public void ReadFile(MusicBuffer buffer)
        {
            Console.WriteLine("[USBStick] Reading music file...");
            Thread.Sleep(1000);
            buffer.Write("🎵 Beethoven Symphony No.9");
            Console.WriteLine("[USBStick] File read complete.");
        }
    }

    class Speaker : IPlayableDevice
    {
        public string Name => "Speaker";
        public void Initialize() => Console.WriteLine($"{Name} initialized.");

        public void Play(MusicBuffer buffer)
        {
            string music = buffer.Read();
            Console.WriteLine($"[Speaker] Playing: {music}");
            Thread.Sleep(1500);
            Console.WriteLine("[Speaker] Playback finished.");
        }
    }
    #endregion

    #region Process
    class Process
    {
        public string Name { get; }
        private Action Task;

        public Process(string name, Action task)
        {
            Name = name;
            Task = task;
        }

        public void Run()
        {
            Console.WriteLine($"\n[Process: {Name}] Starting on thread {Thread.CurrentThread.ManagedThreadId}...");
            Task.Invoke();
            Console.WriteLine($"[Process: {Name}] Finished.");
        }

        public void StartThreaded()
        {
            Thread thread = new Thread(new ThreadStart(Run));
            thread.Start();
        }
    }
    #endregion

    #region Kernel
    class MiniKernel
    {
        private Dictionary<string, IDevice> devices = new Dictionary<string, IDevice>();
        private List<Process> processes = new List<Process>();
        private MusicBuffer buffer = new MusicBuffer();

        public void RegisterDevice(IDevice device)
        {
            device.Initialize();
            devices[device.Name] = device;
        }

        public void CreateMusicProcess(string processName, string readerName, string playerName)
        {
            var reader = devices[readerName] as IReadableDevice;
            var player = devices[playerName] as IPlayableDevice;

            if (reader == null || player == null)
            {
                Console.WriteLine($"[Kernel] Cannot create process '{processName}': device type mismatch.");
                return;
            }

            Action task = () =>
            {
                reader.ReadFile(buffer);
                player.Play(buffer);
            };

            processes.Add(new Process(processName, task));
        }

        public void Boot()
        {
            Console.WriteLine("\n🧠 Kernel booting with abstracted process model...\n");

            foreach (var process in processes)
            {
                process.StartThreaded();
            }
        }
    }
    #endregion

}