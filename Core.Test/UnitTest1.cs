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
            var syscall = kernel.GetSyscall();

            // Simulate reading from USB and playing music concurrently
            kernel.AddProcess("ReadMusicFile", () => syscall.Invoke("USBStick", "ReadFile"));
            kernel.AddProcess("PlayMusic", () => syscall.Invoke("Speaker", "Play", "Beethoven Symphony No.9"));

            kernel.RunConcurrent();

            Assert.Pass();
        }
    }

    #region Devices
    interface IDevice
    {
        string Name { get; }
        List<string> SupportedActions { get; }
        void Initialize();
        void PerformAction(string action, string data = null);
    }

    class USBStick : IDevice
    {
        public string Name => "USBStick";
        public List<string> SupportedActions => new List<string> { "ReadFile" };

        public void Initialize() => Console.WriteLine($"{Name} initialized.");

        public void PerformAction(string action, string data = null)
        {
            if (action == "ReadFile")
            {
                Console.WriteLine($"{Name} reading music file...");
                Thread.Sleep(1000); // Simulate read delay
                Console.WriteLine($"{Name} finished reading file.");
            }
            else Console.WriteLine($"{Name} cannot perform '{action}'.");
        }
    }

    class Speaker : IDevice
    {
        public string Name => "Speaker";
        public List<string> SupportedActions => new List<string> { "Play" };

        public void Initialize() => Console.WriteLine($"{Name} initialized.");

        public void PerformAction(string action, string data = null)
        {
            if (action == "Play")
            {
                Console.WriteLine($"{Name} playing music: 🎵 {data}");
                Thread.Sleep(1500); // Simulate playback
                Console.WriteLine($"{Name} finished playing.");
            }
            else Console.WriteLine($"{Name} cannot perform '{action}'.");
        }
    }
    #endregion

    #region Registry & System Calls
    class DeviceRegistry
    {
        private Dictionary<string, IDevice> devices = new Dictionary<string, IDevice>();

        public void RegisterDevice(IDevice device)
        {
            device.Initialize();
            devices[device.Name] = device;
        }

        public IDevice GetDevice(string name) => devices.ContainsKey(name) ? devices[name] : null;
    }

    class SystemCallHandler
    {
        private DeviceRegistry registry;

        public SystemCallHandler(DeviceRegistry registry)
        {
            this.registry = registry;
        }

        public void Invoke(string deviceName, string action, string data = null)
        {
            var device = registry.GetDevice(deviceName);
            if (device == null)
            {
                Console.WriteLine($"[System Call] Device '{deviceName}' not found.");
                return;
            }

            if (!device.SupportedActions.Contains(action))
            {
                Console.WriteLine($"[System Call] Action '{action}' not supported by '{deviceName}'.");
                return;
            }

            Console.WriteLine($"[System Call] Invoking '{action}' on '{deviceName}'...");
            device.PerformAction(action, data);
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
        private List<Process> processes = new List<Process>();
        private DeviceRegistry registry = new DeviceRegistry();
        private SystemCallHandler syscall;

        public MiniKernel()
        {
            registry.RegisterDevice(new USBStick());
            registry.RegisterDevice(new Speaker());
            syscall = new SystemCallHandler(registry);
        }

        public void AddProcess(string name, Action task)
        {
            processes.Add(new Process(name, task));
        }

        public void RunConcurrent()
        {
            Console.WriteLine("\n🧠 Mini Kernel Booting with Threads...\n");
            foreach (var process in processes)
            {
                process.StartThreaded();
            }
        }

        public SystemCallHandler GetSyscall() => syscall;
    }
    #endregion

}