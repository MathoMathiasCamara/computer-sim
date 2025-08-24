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

            var usb = new USBStick();
            var ruleEngine = new RuleEngine(kernel);
            var manager = new DeviceManager(ruleEngine);
            var scanner = new DeviceScanner(kernel, manager);

            scanner.AddKnownDevice(usb);

            ruleEngine.AddRule(new Rule
            {
                Match = (e) => e.DeviceClass == "Storage" && e.FileType == "music",
                ProcessName = "MusicPlayback",
                Steps = new List<ProcessStep>
            {
                new ProcessStep
                {
                    Capability = "read",
                    Execute = (device, buffer) => (device as IReadableDevice)?.ReadFile(buffer)
                },
                new ProcessStep
                {
                    Capability = "play",
                    Execute = (device, buffer) => (device as IPlayableDevice)?.Play(buffer)
                }
            }
            });

            usb.Connect();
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
        List<string> Capabilities { get; }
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
        public List<string> Capabilities => new List<string> { "read" };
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
        public List<string> Capabilities => new List<string> { "play" };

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

    #region Process Step
    class ProcessStep
    {
        public string Capability { get; set; }
        public Action<IDevice, MusicBuffer> Execute { get; set; }
    }
    #endregion

    #region Process
    class Process
    {
        public string Name { get; }
        protected Action Task;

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

    #region Dynamic Process
    class DynamicProcess : Process
    {
        public DynamicProcess(string name, List<ProcessStep> steps, MiniKernel kernel)
            : base(name, () =>
            {
                var buffer = kernel.GetBuffer();
                foreach (var step in steps)
                {
                    var device = kernel.GetDeviceByCapability(step.Capability);
                    if (device == null)
                    {
                        Console.WriteLine($"[DynamicProcess] No device found for capability '{step.Capability}'");
                        return;
                    }
                    step.Execute(device, buffer);
                }
            })
        { }
    }
    #endregion

    #region Kernel
    class MiniKernel
    {
        private Dictionary<string, IDevice> devices = new Dictionary<string, IDevice>();
        private Dictionary<string, List<IDevice>> capabilityMap = new Dictionary<string, List<IDevice>>();
        private MusicBuffer buffer = new MusicBuffer();

        public void RegisterDevice(IDevice device)
        {
            device.Initialize();
            devices[device.Name] = device;

            foreach (var cap in device.Capabilities)
            {
                if (!capabilityMap.ContainsKey(cap))
                    capabilityMap[cap] = new List<IDevice>();

                capabilityMap[cap].Add(device);
            }
        }

        public void RegisterDetectedDevice(IDevice device)
        {
            if (!devices.ContainsKey(device.Name))
            {
                RegisterDevice(device);
            }
        }

        public IDevice GetDeviceByCapability(string capability)
        {
            return capabilityMap.ContainsKey(capability) ? capabilityMap[capability][0] : null;
        }

        public MusicBuffer GetBuffer() => buffer;

        public void LaunchProcess(Process process)
        {
            process.Start();
        }
    }
    #endregion

    #region Device Event
    class DeviceEvent
    {
        public string DeviceName { get; set; }
        public string FileType { get; set; }
        public string DeviceClass { get; set; }
        public Dictionary<string, string> Metadata { get; set; } = new Dictionary<string, string>();
    }
    #endregion

    #region Rule Engine
    class Rule
    {
        public Func<DeviceEvent, bool> Match { get; set; }
        public List<ProcessStep> Steps { get; set; }
        public string ProcessName { get; set; }
    }

    class RuleEngine
    {
        private List<Rule> rules = new List<Rule>();
        private MiniKernel kernel;

        public RuleEngine(MiniKernel kernel)
        {
            this.kernel = kernel;
        }

        public void AddRule(Rule rule)
        {
            rules.Add(rule);
        }

        public void Evaluate(DeviceEvent deviceEvent)
        {
            foreach (var rule in rules)
            {
                if (rule.Match(deviceEvent))
                {
                    var process = new DynamicProcess(rule.ProcessName, rule.Steps, kernel);
                    kernel.LaunchProcess(process);
                    break;
                }
            }
        }
    }
    #endregion

    #region Device Manager
    class DeviceManager
    {
        private RuleEngine ruleEngine;

        public DeviceManager(RuleEngine ruleEngine)
        {
            this.ruleEngine = ruleEngine;
        }

        public void OnDeviceDetected(string deviceName, string fileType)
        {
            var deviceEvent = new DeviceEvent
            {
                DeviceName = deviceName,
                FileType = fileType,
                DeviceClass = "Storage",
                Metadata = new Dictionary<string, string> { { "format", "mp3" } }
            };

            ruleEngine.Evaluate(deviceEvent);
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