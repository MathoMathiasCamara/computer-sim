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
            kernel.RegisterDevice(new Speaker());

            var manager = new DeviceManager(kernel);

            var scanner = new DeviceScanner(kernel, manager);
            var usb = new USBStick();

            scanner.AddKnownDevice(usb);

            // Simulate USB plug-in
            usb.Connect();

            // Scan for devices and trigger event
            scanner.Scan();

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

    interface IDetectableDevice : IDevice
    {
        bool IsConnected();
    }
    #endregion

    #region Devices
    class USBStick : IReadableDevice, IDetectableDevice
    {
        public string Name => "USBStick";
        private bool connected = false;

        public void Initialize() => Console.WriteLine($"{Name} initialized.");
        public void Connect() => connected = true;
        public bool IsConnected() => connected;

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

        public void Start()
        {
            Thread thread = new Thread(() =>
            {
                Console.WriteLine($"\n[Process: {Name}] Starting on thread {Thread.CurrentThread.ManagedThreadId}...");
                Task.Invoke();
                Console.WriteLine($"[Process: {Name}] Finished.");
            });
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

        public void RegisterDetectedDevice(IDevice device)
        {
            if (!devices.ContainsKey(device.Name))
            {
                RegisterDevice(device);
            }
        }

        public IDevice GetDevice(string name) => devices.ContainsKey(name) ? devices[name] : null;
        public MusicBuffer GetBuffer() => buffer;

        public void LaunchProcess(Process process)
        {
            processes.Add(process);
            process.Start();
        }
    }
    #endregion

    #region Process Factory
    class ProcessFactory
    {
        private MiniKernel kernel;

        public ProcessFactory(MiniKernel kernel)
        {
            this.kernel = kernel;
        }

        public Process CreateMusicPlaybackProcess(string readerName, string playerName)
        {
            var reader = kernel.GetDevice(readerName) as IReadableDevice;
            var player = kernel.GetDevice(playerName) as IPlayableDevice;
            var buffer = kernel.GetBuffer();

            if (reader == null || player == null)
            {
                Console.WriteLine("[Factory] Invalid device types for music playback.");
                return null;
            }

            return new Process("MusicPlayback", () =>
            {
                reader.ReadFile(buffer);
                player.Play(buffer);
            });
        }
    }
    #endregion

    #region Device Manager
    class DeviceManager
    {
        private MiniKernel kernel;
        private ProcessFactory factory;

        public DeviceManager(MiniKernel kernel)
        {
            this.kernel = kernel;
            this.factory = new ProcessFactory(kernel);
        }

        public void OnDeviceDetected(string deviceName, string fileType)
        {
            Console.WriteLine($"\n[Event] Device '{deviceName}' detected with file type '{fileType}'");

            if (fileType == "music")
            {
                var process = factory.CreateMusicPlaybackProcess(deviceName, "Speaker");
                if (process != null)
                    kernel.LaunchProcess(process);
            }
        }
    }
    #endregion

    #region Device Scanner
    class DeviceScanner
    {
        private List<IDetectableDevice> knownDevices = new List<IDetectableDevice>();
        private MiniKernel kernel;
        private DeviceManager manager;

        public DeviceScanner(MiniKernel kernel, DeviceManager manager)
        {
            this.kernel = kernel;
            this.manager = manager;
        }

        public void AddKnownDevice(IDetectableDevice device)
        {
            knownDevices.Add(device);
        }

        public void Scan()
        {
            foreach (var device in knownDevices)
            {
                if (device.IsConnected())
                {
                    Console.WriteLine($"\n[Scanner] Detected device: {device.Name}");
                    kernel.RegisterDetectedDevice(device);
                    manager.OnDeviceDetected(device.Name, "music");
                }
            }
        }
    }
    #endregion

}