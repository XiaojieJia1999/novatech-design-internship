using System.Collections.Generic;
using System.Linq;
using System.Text;
using System;
using TMPro;
using UnityEditor;
using UnityEngine.UI;
using UnityEngine;

public static partial class TeachingScreenValidation
{
    private const string Level4CpsFolder = RootPrefabFolder + "/level4/cps";
    private const string CpsExplanationSceneFolder = Level4CpsFolder + "/scenes";
    private const int ExpectedCpsScreenCount = 48;
    private const int ExpectedCpsExplanationScreenCount = 20;
    private const int ExpectedCpsDialogueLineCount = 204;
    private const int ExpectedCpsPlayerLineCount = 39;
    private const string CpsFlowArrowHeadSuffix = "_Head";

    private static readonly string[] CpsExplanationStepIds =
    {
        "cps_overview_loop",
        "cps_overview_embedded",
        "cps_overview_iot",
        "cps_sampling_quantization_aliasing",
        "cps_fsm_elements",
        "cps_fsm_traffic_light_example",
        "cps_fsm_moore",
        "cps_fsm_mealy",
        "cps_von_neumann_architecture",
        "cps_von_neumann_cycle_bottleneck",
        "cps_numbers_twos_complement",
        "cps_numbers_overflow_safety",
        "cps_interrupts_architectures",
        "cps_reliability_unused_state_codes",
        "cps_reliability_parity_error_codes",
        "cps_reliability_tmr",
        "cps_reliability_fail_safe",
        "cps_requirements_autonomy_safety",
        "cps_testing_simulation",
        "cps_testing_hil"
    };

    private static readonly Color CpsCyan = new Color(0.04f, 0.55f, 0.72f, 1f);
    private static readonly Color CpsGreen = new Color(0.17f, 0.62f, 0.38f, 1f);
    private static readonly Color CpsOrange = new Color(0.88f, 0.48f, 0.12f, 1f);
    private static readonly Color CpsPurple = new Color(0.44f, 0.34f, 0.72f, 1f);
    private static readonly Color CpsRed = new Color(0.78f, 0.24f, 0.24f, 1f);
    private static readonly Color CpsBlue = new Color(0.22f, 0.48f, 0.78f, 1f);

    private enum CpsLayout
    {
        Cards,
        ComparisonTable,
        ClosedLoop,
        Pyramid,
        ContinuousWave,
        DiscreteWave,
        Sampling,
        StateGraph,
        HybridAutomaton,
        Hysteresis,
        HybridSummary,
        VonNeumann,
        FetchCycle,
        BitField,
        Overflow,
        ParallelBus,
        SerialBus,
        TimerModes,
        TimerCaptureCompare,
        Polling,
        InterruptLifecycle,
        SpiTopology,
        FaultMethods,
        TmrFailSafe,
        RequirementDimensions,
        EvidenceFlow,
        HilLoop,
        FinalLoop
    }

    private sealed class CpsScreenDefinition
    {
        public string stepId;
        public string submoduleFolder;
        public string title;
        public string subtitle;
        public CpsLayout layout;
        public CpsCardDefinition[] cards;
        public CpsTableDefinition table;
        public string footer;
    }

    private sealed class CpsCardDefinition
    {
        public string title;
        public string detail;
        public Color accent;
    }

    private sealed class CpsTableDefinition
    {
        public string[] headers;
        public float[] columnWeights;
        public CpsTableRowDefinition[] rows;
    }

    private sealed class CpsTableRowDefinition
    {
        public string[] cells;
        public Color accent;
    }

    private static readonly CpsScreenDefinition[] CpsScreens =
    {
        Diagram(
            "cps_overview_loop", "broad_overview", "What makes a system cyber-physical?",
            "Algorithms observe a physical process, decide in time, and act back on the same process.",
            CpsLayout.ClosedLoop,
            "The defining feature is the closed, coordinated physical <-> computing loop.",
            Card("Physical process", "Greenhouse climate and soil conditions change in the real world.", CpsGreen),
            Card("Sensors", "Temperature, humidity, and soil moisture become controller data.", CpsCyan),
            Card("Controller", "Software compares measurements with targets and computes a timely decision.", CpsPurple),
            Card("Actuators", "Ventilation, heating, and irrigation change the same environment.", CpsOrange)),

        Cards(
            "cps_overview_embedded", "broad_overview", "Embedded system: the computer inside",
            "An embedded system is a dedicated computer built into a device for a local purpose.",
            "Embedded and CPS can overlap; the distinction is the main design focus.",
            Card("Primary focus", "The processor, memory, software, and interfaces inside one product.", CpsPurple),
            Card("Typical boundary", "It may read inputs and drive outputs without modelling a tightly coupled physical process.", CpsCyan),
            Card("Example", "A microwave controller runs a dedicated sequence inside the appliance.", CpsOrange)),

        Cards(
            "cps_overview_iot", "broad_overview", "IoT: connected devices and data exchange",
            "IoT emphasizes connectivity, remote data, services, and communication between devices.",
            "An IoT system can also be a CPS when connection supports a tight automatic control loop.",
            Card("Primary focus", "Devices report data through a network to other devices, cloud services, or dashboards.", CpsCyan),
            Card("Typical response", "A person or remote service may interpret the data before action happens.", CpsBlue),
            Card("Example", "A connected energy meter reports usage for remote monitoring and billing.", CpsGreen)),

        Comparison(
            "cps_overview_comparison", "broad_overview", "CPS, embedded system, and IoT",
            "Compare the main focus; these categories can overlap in one real product.",
            "Classify by the strongest design emphasis, not by assuming the categories are mutually exclusive.",
            new[] { "Dimension", "CPS", "Embedded system", "IoT" },
            new[] { 0.85f, 1.35f, 1.25f, 1.25f },
            Row(CpsCyan, "Main focus", "Tight physical-computing coordination", "Dedicated computer inside a device", "Connected devices and data exchange"),
            Row(CpsGreen, "Feedback", "Usually a closed automatic loop", "May be local and open or closed", "May stop at monitoring or remote advice"),
            Row(CpsPurple, "Timing", "Often time-critical", "Depends on the device task", "Often network/service driven"),
            Row(CpsOrange, "Example", "Autonomous factory cell", "Microwave controller", "Connected energy meter")),

        Cards(
            "cps_5c_levels", "five_c_pyramid", "The five functional levels of manufacturing CPS",
            "Each level adds a new capability while depending on the data and functions below it.",
            "Read bottom to top: connection -> information -> cyber -> cognition -> configuration.",
            Card("I  Smart Connection", "Plug-and-play sensors collect trustworthy machine data.", CpsCyan),
            Card("II  Data-to-Information", "Analytics turn raw data into health, degradation, and performance information.", CpsGreen),
            Card("III  Cyber", "A digital twin compares machines and reveals variation.", CpsPurple),
            Card("IV  Cognition", "Clear visual evidence supports collaborative diagnosis and decisions.", CpsOrange),
            Card("V  Configuration", "The system self-adjusts, self-optimizes, and improves resilience.", CpsRed)),

        Diagram(
            "cps_5c_pyramid", "five_c_pyramid", "How the 5C pyramid builds capability",
            "Higher levels use the outputs of every lower level; skipping a foundation makes the result unreliable.",
            CpsLayout.Pyramid,
            "Input becomes information, shared understanding, human decision support, and finally adaptive action.",
            Card("I  Smart Connection", "Reliable data", CpsCyan),
            Card("II  Data-to-Information", "Useful health and prediction", CpsGreen),
            Card("III  Cyber", "Digital twin and comparison", CpsPurple),
            Card("IV  Cognition", "Diagnosis and decisions", CpsOrange),
            Card("V  Configuration", "Self-adjustment and resilience", CpsRed)),

        Diagram(
            "cps_continuous_intro", "continuous_discrete", "Continuous signals in the physical world",
            "A continuous value and time can vary smoothly between any two observations.",
            CpsLayout.ContinuousWave,
            "Examples include temperature, pressure, position, sound, and vibration before digitization.",
            Card("Value", "Infinitely many possible values within the physical range.", CpsGreen),
            Card("Time", "The process evolves continuously, not only at controller clock ticks.", CpsCyan)),

        Diagram(
            "cps_discrete_intro", "continuous_discrete", "Discrete data inside the controller",
            "A digital computer observes selected times and stores values in finite numeric steps.",
            CpsLayout.DiscreteWave,
            "Discrete does not mean inaccurate by definition; accuracy depends on sampling and numeric resolution.",
            Card("Sampled time", "The controller receives a new observation at selected clocked instants.", CpsCyan),
            Card("Quantized value", "Each observation is rounded to one representable digital level.", CpsPurple)),

        Comparison(
            "cps_continuous_discrete_comparison", "continuous_discrete", "Continuous vs discrete",
            "The CPS must translate between smoothly changing physics and clocked numeric computation.",
            "Sampling selects times; quantization selects representable values.",
            new[] { "Dimension", "Continuous", "Discrete" },
            new[] { 0.9f, 1.55f, 1.55f },
            Row(CpsGreen, "Time", "Changes smoothly", "Observed at selected clock ticks"),
            Row(CpsCyan, "Value", "Any value in a range", "One of finite stored levels"),
            Row(CpsPurple, "Typical form", "Physical or analog signal", "Digital number in memory"),
            Row(CpsOrange, "CPS bridge", "Sensor signal enters the ADC", "Samples drive the control algorithm")),

        Diagram(
            "cps_sampling_quantization_aliasing", "continuous_discrete", "Sampling, ADC, quantization, and aliasing",
            "The ADC samples the sensor regularly and rounds each observation to a digital value.",
            CpsLayout.Sampling,
            "For a fastest frequency fmax, 2 x fmax is the theoretical Nyquist minimum; practical designs add margin.",
            Card("Sampling", "Choose observations at regular time intervals.", CpsCyan),
            Card("Quantization", "Round each observation to a representable code.", CpsPurple),
            Card("Aliasing", "Too few samples can make a fast signal appear to be a different slow signal.", CpsRed)),

        Diagram(
            "cps_fsm_elements", "finite_state_machines", "Finite State Machine: states and transitions",
            "A controller occupies one state; an input enables a labelled transition; behavior produces an output.",
            CpsLayout.StateGraph,
            "A state graph makes allowed modes and changes explicit before code is written.",
            Card("State", "One current operating mode.", CpsPurple),
            Card("Input", "An event or condition read by the controller.", CpsCyan),
            Card("Transition", "A permitted move from one state to another.", CpsOrange),
            Card("Output", "The action produced by a state or transition.", CpsGreen)),

        Diagram(
            "cps_fsm_traffic_light_example", "finite_state_machines", "Apply an FSM to a traffic-light controller",
            "The generic FSM roles become concrete states, timed inputs, transitions, and lamp outputs.",
            CpsLayout.StateGraph,
            "RED + AMBER is one controller state that lights the existing red and amber lamps together.",
            Card("States", "Red, Red + Amber, Green, and Amber.", CpsPurple),
            Card("Input", "A timer event enables the next change.", CpsCyan),
            Card("Transitions", "Directed arrows define the legal cycle.", CpsOrange),
            Card("Outputs", "Each state commands three physical lamps.", CpsGreen)),

        Cards(
            "cps_fsm_moore", "finite_state_machines", "Moore machine: state determines output",
            "COIN or PUSH selects a transition. The output comes from the state reached, not directly from the input.",
            "Read the graph as INPUT -> NEXT STATE -> state OUTPUT.",
            Card("Rule", "output = function(current state)", CpsPurple),
            Card("Strength", "The output stays stable while the state does not change.", CpsGreen),
            Card("Turnstile example", "COIN or PUSH selects the next state; LOCK ON or OFF belongs to that state.", CpsCyan)),

        Cards(
            "cps_fsm_mealy", "finite_state_machines", "Mealy machine: input can change the output",
            "An input selects a path and its output; even a self-loop can emit an output.",
            "Read each edge as INPUT / OUTPUT; a self-loop can still change output.",
            Card("Rule", "output = function(current state, current input)", CpsOrange),
            Card("Strength", "An input can emit output immediately, even on a self-loop.", CpsCyan),
            Card("Design caution", "Input timing or glitches can directly affect the output path.", CpsRed)),

        Comparison(
            "cps_fsm_moore_mealy_comparison", "finite_state_machines", "Moore vs Mealy",
            "Both use states and transitions; they attach output behavior to different information.",
            "Choose the form that makes timing, stability, and intended reactions easiest to verify.",
            new[] { "Dimension", "Moore", "Mealy" },
            new[] { 0.9f, 1.55f, 1.55f },
            Row(CpsPurple, "Output depends on", "Current state", "Current state and current input"),
            Row(CpsGreen, "Output changes", "After entering a different-output state", "As soon as state or relevant input changes"),
            Row(CpsCyan, "Graph notation", "Output attached to state", "input / output on transition"),
            Row(CpsOrange, "Trade-off", "Stable and easy to reason about", "Responsive, but input behavior needs care")),

        Diagram(
            "cps_hybrid_automaton", "hybrid_automata", "Hybrid automaton: modes with continuous dynamics",
            "A hybrid CPS combines discrete operating modes with a continuous equation inside each mode.",
            CpsLayout.HybridAutomaton,
            "The air conditioner changes mode discretely while room temperature continues to evolve.",
            Card("Cool mode", "Temperature falls: T' = -1 °C/s.", CpsCyan),
            Card("Wait mode", "Temperature rises slowly: T' = +0.1 °C/s.", CpsOrange)),

        Diagram(
            "cps_hysteresis_thresholds", "hybrid_automata", "Hysteresis: two thresholds protect the equipment",
            "Switch on above 25 °C and switch off below 20 °C instead of toggling at one boundary.",
            CpsLayout.Hysteresis,
            "The deliberate 20-25 °C gap prevents rapid on/off chatter near a noisy threshold.",
            Card("Single threshold", "Small noise can repeatedly cross one boundary and trigger chatter.", CpsRed),
            Card("Hysteresis", "Different on/off guards create a stable band between decisions.", CpsGreen)),

        Diagram(
            "cps_hybrid_hysteresis_summary", "hybrid_automata", "Hybrid model parts and reset maps",
            "Modes, dynamics, guards, reset maps, and hysteresis describe both continuous evolution and discrete events.",
            CpsLayout.HybridSummary,
            "A reset map changes a variable at a transition, such as reversing velocity when a ball hits the floor.",
            Card("Mode", "Discrete operating condition.", CpsPurple),
            Card("Dynamics", "Continuous change inside a mode.", CpsCyan),
            Card("Guard", "Condition that enables a transition.", CpsOrange),
            Card("Reset map", "Value update applied at the transition.", CpsGreen)),

        Diagram(
            "cps_von_neumann_architecture", "von_neumann", "The Von Neumann controller architecture",
            "CPU, shared program/data memory, and input/output communicate over buses.",
            CpsLayout.VonNeumann,
            "Address selects a location; data moves both ways; control carries CPU commands outward and status or interrupts back.",
            Card("CPU", "Control Unit + Arithmetic-Logic Unit", CpsPurple),
            Card("Memory", "Program instructions and data share storage.", CpsBlue),
            Card("Input / Output", "Reads peripherals and drives external hardware.", CpsGreen)),

        Diagram(
            "cps_von_neumann_cycle_bottleneck", "von_neumann", "Fetch, decode, execute - and the shared-bus limit",
            "The CPU repeats one instruction cycle while program and data transfers compete for a shared path.",
            CpsLayout.FetchCycle,
            "SISD processes one instruction stream on one data stream; the shared transfer path can become the bottleneck.",
            Card("Fetch", "Read the next instruction from memory.", CpsCyan),
            Card("Decode", "Determine the operation and operands.", CpsPurple),
            Card("Execute", "Perform the operation and update state.", CpsOrange),
            Card("Store / next", "Write results and advance the program.", CpsGreen)),

        Diagram(
            "cps_numbers_unsigned", "numbers_overflow", "Unsigned fixed-width integers",
            "All bits represent magnitude, so an 8-bit unsigned integer stores 0 through 255.",
            CpsLayout.BitField,
            "Use unsigned values when the quantity cannot be negative and the full positive range is useful.",
            Card("UINT8", "8 bits, range 0..255.", CpsCyan),
            Card("Example", "0b11111111 = 255.", CpsGreen)),

        Diagram(
            "cps_numbers_twos_complement", "numbers_overflow", "Two's complement signed integers",
            "The most significant bit has negative weight, giving one zero and ordinary binary addition hardware.",
            CpsLayout.BitField,
            "An 8-bit signed two's-complement value ranges from -128 through 127.",
            Card("Positive", "0b01100100 = +100.", CpsGreen),
            Card("Negative", "0b10000000 = -128.", CpsRed)),

        Diagram(
            "cps_numbers_floating_point", "numbers_overflow", "Floating-point numbers",
            "IEEE-754 represents a wide dynamic range with sign, exponent, and fraction fields.",
            CpsLayout.BitField,
            "Floating point supports fractions but has finite precision and special values that control software must handle.",
            Card("Sign", "Positive or negative.", CpsRed),
            Card("Exponent", "Scales the represented magnitude.", CpsPurple),
            Card("Fraction", "Stores significant precision bits.", CpsCyan)),

        Comparison(
            "cps_numbers_comparison", "numbers_overflow", "Choosing a numeric representation",
            "Select a type by sign, range, precision, speed, memory, and the physical consequence of an error.",
            "Always prove that every expected and fault-case value fits the chosen representation.",
            new[] { "Dimension", "Unsigned integer", "Two's complement", "Floating point" },
            new[] { 0.85f, 1.25f, 1.25f, 1.35f },
            Row(CpsCyan, "Best for", "Non-negative whole values", "Positive and negative whole values", "Large range or fractional values"),
            Row(CpsGreen, "Strength", "Maximum positive range per bit", "Simple signed arithmetic; one zero", "Wide dynamic range"),
            Row(CpsPurple, "Limit", "Cannot represent negatives", "Fixed range and resolution", "Rounding and finite precision"),
            Row(CpsOrange, "CPS example", "Pulse count", "Signed position error", "Model coefficient")),

        Diagram(
            "cps_numbers_overflow_safety", "numbers_overflow", "Overflow can reverse a physical decision",
            "If a result exceeds its bit range, wraparound can silently turn a large value into zero or a negative value.",
            CpsLayout.Overflow,
            "Prevent overflow with a wide enough type, deliberate scaling, range analysis, checks, and safe saturation.",
            Card("Unsigned carry", "255 + 1 in UINT8 wraps to 0.", CpsCyan),
            Card("Signed overflow", "100 + 80 in INT8 wraps to -76.", CpsRed),
            Card("Physical risk", "A sign flip can command an actuator in the wrong direction.", CpsOrange)),

        Diagram(
            "cps_interfaces_parallel", "interfaces", "Parallel interface",
            "Several bits travel at the same time on several data wires.",
            CpsLayout.ParallelBus,
            "Parallel links can move a word per transfer, but consume pins and become harder to route and synchronize over distance.",
            Card("Transfer", "Many data bits per clocked transfer.", CpsGreen),
            Card("Physical cost", "More pins, wires, routing space, and skew control.", CpsOrange)),

        Diagram(
            "cps_interfaces_serial", "interfaces", "Serial interface",
            "Bits travel one after another over a small number of signal wires.",
            CpsLayout.SerialBus,
            "Serial does not automatically mean slow; it reduces wiring and can use high bit rates.",
            Card("Transfer", "A timed stream of bits.", CpsCyan),
            Card("Physical benefit", "Fewer pins and simpler wiring.", CpsGreen),
            Card("Need", "Both ends must agree on timing or share a clock.", CpsPurple)),

        Comparison(
            "cps_interfaces_serial_parallel_comparison", "interfaces", "Parallel vs serial",
            "Choose the interface from pin budget, distance, synchronization, throughput, and hardware complexity.",
            "Use the requirements of the link; neither form is universally faster or better.",
            new[] { "Dimension", "Parallel", "Serial" },
            new[] { 0.9f, 1.55f, 1.55f },
            Row(CpsGreen, "Data path", "Several bits at once", "Bits one after another"),
            Row(CpsCyan, "Wires / pins", "Many", "Few"),
            Row(CpsPurple, "Timing", "Clock plus lane alignment", "Shared clock or agreed baud framing"),
            Row(CpsOrange, "Typical fit", "Short internal high-width path", "Pin-limited peripheral or longer link")),

        Diagram(
            "cps_interfaces_async_spi", "interfaces", "Two common serial patterns: async serial and SPI",
            "Async serial frames bytes at an agreed baud rate; SPI uses a master-provided clock and chip select.",
            CpsLayout.SpiTopology,
            "SPI shares SCLK, MOSI, and MISO; each slave has its own chip-select, and MOSI/MISO support full-duplex.",
            Card("Async serial", "START -> data bits -> optional PARITY -> STOP at an agreed baud rate.", CpsCyan),
            Card("SPI master", "One master provides SCLK and selects a slave.", CpsPurple),
            Card("Shared lines", "SCLK, MOSI, and MISO reach every slave.", CpsGreen),
            Card("Per-slave CS", "Each slave has a separate chip-select line.", CpsOrange)),

        Diagram(
            "cps_timers_counter_modes", "timing_timers", "Timer counter, one-shot, and auto-reload",
            "A hardware timer counts clock ticks so events happen at deliberate, repeatable times.",
            CpsLayout.TimerModes,
            "One-shot creates one delay; auto-reload creates a steady periodic time base.",
            Card("Counter", "Increments from a hardware clock.", CpsCyan),
            Card("One-shot", "Stops after one terminal count.", CpsOrange),
            Card("Auto-reload", "Restarts after every terminal count.", CpsGreen)),

        Comparison(
            "cps_timers_mode_comparison", "timing_timers", "One-shot vs auto-reload timer",
            "The counter mechanism is shared; the behavior after terminal count is different.",
            "Choose one-shot for a single scheduled event and auto-reload for a recurring time base.",
            new[] { "Dimension", "One-shot", "Auto-reload" },
            new[] { 0.9f, 1.55f, 1.55f },
            Row(CpsOrange, "After terminal count", "Stops or waits for re-arm", "Reloads and counts again"),
            Row(CpsCyan, "Timing pattern", "One interval", "Repeated equal intervals"),
            Row(CpsPurple, "CPU role", "Starts or re-arms when needed", "Receives steady periodic events"),
            Row(CpsGreen, "Example", "Single timeout", "Control-loop sampling tick")),

        Diagram(
            "cps_timers_capture_compare_pwm", "timing_timers", "Input capture, output compare, and PWM",
            "Timer peripherals timestamp external events and schedule output changes without constant CPU polling.",
            CpsLayout.TimerCaptureCompare,
            "Capture measures when an input edge happened; compare acts at a programmed count; repeated compares create PWM.",
            Card("Input capture", "Latch the counter value on an external edge.", CpsCyan),
            Card("Output compare", "Change an output when count equals a programmed value.", CpsPurple),
            Card("PWM", "Repeated compare events create a controllable duty cycle.", CpsOrange)),

        Diagram(
            "cps_interrupts_polling", "interrupts", "Polling: the CPU keeps asking",
            "A polling loop repeatedly reads an input and checks whether an event has happened.",
            CpsLayout.Polling,
            "Polling is simple and predictable, but wastes cycles and can delay an event until the next check.",
            Card("Simple", "The main loop controls every check.", CpsGreen),
            Card("Cost", "No-event checks still consume CPU time.", CpsOrange),
            Card("Latency", "An event waits until the loop reaches that input.", CpsRed)),

        Diagram(
            "cps_interrupts_irq", "interrupts", "Interrupt request and ISR lifecycle",
            "An IRQ asks the CPU to pause normal work, run the correct service routine, then resume.",
            CpsLayout.InterruptLifecycle,
            "Keep the ISR bounded: acknowledge the source, do urgent work, record state, and return.",
            Card("IRQ", "A peripheral signals an event.", CpsCyan),
            Card("ISR", "The CPU runs event-specific urgent code.", CpsPurple),
            Card("Return", "Saved main-program context is restored.", CpsGreen)),

        Comparison(
            "cps_interrupts_polling_irq_comparison", "interrupts", "Polling vs interrupt",
            "Both detect events; they differ in who initiates attention and how CPU time is spent.",
            "Use IRQ for time-critical asynchronous events; polling can suit simple or deliberately sampled status.",
            new[] { "Dimension", "Polling", "Interrupt" },
            new[] { 0.9f, 1.55f, 1.55f },
            Row(CpsGreen, "Initiator", "CPU asks repeatedly", "Peripheral requests attention"),
            Row(CpsOrange, "Idle cost", "Repeated checks consume cycles", "CPU can do other work"),
            Row(CpsCyan, "Reaction", "At the next poll", "After interrupt latency"),
            Row(CpsPurple, "Complexity", "Simple control flow", "Priority, context, and shared data need care")),

        Cards(
            "cps_interrupts_architectures", "interrupts", "Reactive, timer-triggered interactive, and vectored IRQ",
            "Interrupt architecture determines when work starts and how the CPU finds the right service routine.",
            "A vectored controller identifies the source and routes the CPU directly to the corresponding ISR.",
            Card("Reactive", "Act when an asynchronous IRQ arrives from the environment.", CpsCyan),
            Card("Timer-triggered interactive", "Use a timer IRQ to decide at regular scheduled instants.", CpsGreen),
            Card("Vectored controller", "Supplies the source-specific ISR address quickly.", CpsPurple)),

        Diagram(
            "cps_reliability_unused_state_codes", "reliability_safety", "Handle unused FSM state codes",
            "Noise can push the state register into an illegal code; detect it and enter a defined error or safe state.",
            CpsLayout.StateGraph,
            "Every unused code needs an explicit recovery transition so actuator behavior never becomes undefined.",
            Card("Valid states", "Normal FSM codes have defined behavior.", CpsCyan),
            Card("Illegal code", "A bit flip reaches an unused encoding.", CpsRed),
            Card("Detector", "Recognize every unused state code.", CpsPurple),
            Card("Recovery", "Enter a defined error or safe state.", CpsGreen)),

        Diagram(
            "cps_reliability_parity_error_codes", "reliability_safety", "Parity and error-detecting codes",
            "A redundant check bit can reveal selected corrupted data patterns in storage or communication.",
            CpsLayout.BitField,
            "Parity detects a single flipped bit, but it does not locate or correct the corrupted bit.",
            Card("Data word", "Bits are stored or transmitted with a check bit.", CpsCyan),
            Card("Parity bit", "Encodes whether the number of ones is even or odd.", CpsPurple),
            Card("Mismatch", "Recomputed parity disagrees after corruption.", CpsRed),
            Card("Response", "Reject the word or start defined recovery.", CpsOrange)),

        Diagram(
            "cps_reliability_tmr", "reliability_safety", "Triple Modular Redundancy: 2-of-3 voting",
            "Three independent replicas compute the same command and the voter accepts the majority result.",
            CpsLayout.TmrFailSafe,
            "TMR masks one qualified independent replica disagreement; common-cause faults still need other controls.",
            Card("Replica A", "Output 1", CpsCyan),
            Card("Replica B", "Output 1", CpsGreen),
            Card("Replica C", "Disagreeing output 0", CpsRed),
            Card("2-of-3 voter", "Send majority output 1.", CpsOrange)),

        Diagram(
            "cps_reliability_fail_safe", "reliability_safety", "Fail-safe: enter a predefined safe state",
            "When control can no longer be trusted, enter a predefined physical safe state.",
            CpsLayout.FaultMethods,
            "Specify the trigger, safe physical condition, action sequence, and deadline before a fault occurs.",
            Card("Loss of trust", "A serious fault makes continued control unsafe.", CpsRed),
            Card("Fault monitor", "Detect the trigger for the safe response.", CpsCyan),
            Card("Safe action", "Remove hazardous power and stop controllably.", CpsOrange),
            Card("Safe state", "The physical process reaches a stable condition.", CpsGreen)),

        Diagram(
            "cps_requirements_dimensions", "requirements", "Measurable CPS requirement dimensions",
            "A complete specification constrains timing, sampling, accuracy, numeric range, autonomy, and fault response.",
            CpsLayout.RequirementDimensions,
            "Each value must state a quantity, limit, operating condition, and the system behavior it constrains.",
            Card("Deadline", "Maximum allowed decision or action latency.", CpsRed),
            Card("Sampling rate", "Rate justified by the fastest relevant signal.", CpsCyan),
            Card("Accuracy", "Maximum acceptable control or measurement error.", CpsGreen),
            Card("Range", "All normal and fault-case values fit without overflow.", CpsPurple)),

        Cards(
            "cps_requirements_autonomy_safety", "requirements", "Autonomy level and fail-safe behavior",
            "State who decides and exactly what happens when required information or control authority is lost.",
            "Autonomy is a design choice: monitor, advise, or auto-act; fail-safe is the defined physical response to loss of trust.",
            Card("Monitor", "Report state; a person decides and acts.", CpsCyan),
            Card("Advise", "Recommend an action; a person authorizes it.", CpsBlue),
            Card("Auto-act", "The controller decides and changes the process automatically.", CpsPurple),
            Card("Fail-safe", "Enter a named safe condition within a stated time.", CpsRed)),

        Comparison(
            "cps_requirements_need_to_spec", "requirements", "Turn a need into a measurable CPS specification",
            "Replace vague intent with quantities, bounds, timing, operating conditions, and fault behavior.",
            "Keep testing language for the verification plan; the requirement first states what the system must achieve.",
            new[] { "Vague need", "Measurable requirement" },
            new[] { 1.05f, 2.55f },
            Row(CpsCyan, "Track dangerous vibration.", "Measure components up to 1 kHz using a sample rate >= 2 kHz."),
            Row(CpsRed, "React quickly.", "Complete each control decision within 5 ms."),
            Row(CpsGreen, "Hold accurate position.", "Keep absolute position error <= 0.1 mm in the stated load range."),
            Row(CpsPurple, "Do not overflow.", "Every counter value shall remain within the selected 16-bit range."),
            Row(CpsOrange, "Stop safely if sensing fails.", "Enter Safe Stop within 10 ms after confirmed sensor loss.")),

        Diagram(
            "cps_testing_evidence_methods", "testing_system", "Requirement -> method -> metric -> pass/fail",
            "Verification is traceable evidence, not a demonstration that merely looks correct.",
            CpsLayout.EvidenceFlow,
            "Cover logic, timing, range, and faults; tie every pass/fail rule back to a requirement.",
            Card("FSM / logic", "Drive every state and transition, including illegal inputs.", CpsPurple),
            Card("Timing", "Measure deadlines and interrupt latency under load.", CpsCyan),
            Card("Range", "Push values to numeric and physical limits.", CpsOrange),
            Card("Fault injection", "Cut a sensor or bus and confirm the fail-safe response.", CpsRed)),

        Cards(
            "cps_testing_simulation", "testing_system", "Simulation: explore the model first",
            "Software models let engineers exercise plant behavior, controller logic, and extreme scenarios early.",
            "Simulation is fast and repeatable, but its evidence is only as trustworthy as the model assumptions.",
            Card("What is real?", "Controller logic and plant behavior are represented in software models.", CpsPurple),
            Card("Strength", "Fast scenario coverage without risking hardware.", CpsGreen),
            Card("Limit", "Model errors can hide real timing, I/O, and hardware effects.", CpsOrange)),

        Diagram(
            "cps_testing_hil", "testing_system", "Hardware-in-the-Loop: real controller, simulated plant",
            "HIL connects the real controller and I/O timing to a real-time simulated physical process.",
            CpsLayout.HilLoop,
            "HIL exposes controller integration and timing safely before the real machine is placed at risk.",
            Card("Real", "Controller hardware, production code, and I/O timing.", CpsGreen),
            Card("Simulated", "Plant dynamics, sensors, loads, and injected faults.", CpsPurple),
            Card("Evidence", "Measured behavior against requirement limits.", CpsCyan)),

        Comparison(
            "cps_testing_simulation_hil_comparison", "testing_system", "Simulation vs Hardware-in-the-Loop",
            "Use simulation for broad early exploration and HIL when real controller hardware and timing must be included.",
            "A staged test strategy moves from model evidence to hardware evidence before exposing the real plant.",
            new[] { "Dimension", "Simulation", "Hardware-in-the-Loop" },
            new[] { 0.9f, 1.55f, 1.55f },
            Row(CpsPurple, "Controller", "Software model or software under test", "Real controller hardware and code"),
            Row(CpsCyan, "Plant", "Simulated", "Real-time simulated"),
            Row(CpsGreen, "Best use", "Early logic and scenario exploration", "I/O, timing, integration, and safe fault tests"),
            Row(CpsOrange, "Remaining gap", "Model and hardware effects", "The real plant and final installation")),

        Diagram(
            "cps_system_final_intro", "final_system", "Assemble the complete CPS control loop",
            "Place sensing, computation, timing, driving, actuation, and physical feedback in one closed system.",
            CpsLayout.FinalLoop,
            "The timer schedules sampling; the actuator changes the process; the sensor closes the feedback path.",
            Card("Physical process", "The real behavior being controlled.", CpsGreen),
            Card("Sensor + ADC", "Measure and digitize the process.", CpsCyan),
            Card("Controller", "Compute the control decision.", CpsPurple),
            Card("Driver + actuator", "Apply the decision physically.", CpsOrange),
            Card("Timer / clock", "Trigger sampling and control ticks.", CpsBlue))
    };

    [MenuItem("Tools/Training/Validate CPS Teaching Screens")]
    public static void ValidateCpsTeachingScreensMenu()
    {
        Debug.Log(ValidateCpsTeachingScreens());
    }

    public static string ValidateCpsTeachingScreens()
    {
        List<string> issues = new List<string>();
        HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        Dictionary<string, int> orderById = new Dictionary<string, int>(StringComparer.Ordinal);
        int existing = 0;
        int explanationSceneCount = 0;
        HashSet<string> dialogueLineIds = new HashSet<string>(StringComparer.Ordinal);
        int dialogueLineCount = 0;
        int playerLineCount = 0;

        if (CpsScreens.Length != ExpectedCpsScreenCount)
        {
            issues.Add($"definition count is {CpsScreens.Length}, expected {ExpectedCpsScreenCount}");
        }

        for (int i = 0; i < CpsScreens.Length; i++)
        {
            CpsScreenDefinition definition = CpsScreens[i];
            if (definition == null || string.IsNullOrWhiteSpace(definition.stepId))
            {
                issues.Add($"definition {i} has no step id");
                continue;
            }

            if (!ids.Add(definition.stepId))
            {
                issues.Add($"duplicate step id: {definition.stepId}");
            }

            orderById[definition.stepId] = i;
            ValidateCpsDefinition(definition, i, issues);

            string path = GetCpsPrefabPath(definition);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                issues.Add($"missing prefab: {path}");
                continue;
            }

            existing++;
            ValidateCpsPrefab(path, definition, issues);
            ValidateCpsDialogueHighlights(
                definition,
                prefab,
                issues,
                dialogueLineIds,
                ref dialogueLineCount,
                ref playerLineCount);

            Transform[] prefabTransforms = prefab.GetComponentsInChildren<Transform>(true);
            for (int transformIndex = 0; transformIndex < prefabTransforms.Length; transformIndex++)
            {
                string objectName = prefabTransforms[transformIndex].name;
                if (objectName == "ModuleVisual"
                    || objectName == "ParallelConnectorVisual"
                    || objectName == "SerialConnectorVisual"
                    || objectName == "TimerVisual"
                    || objectName == "FailSafeVisual")
                {
                    issues.Add($"{definition.stepId}: obsolete small module visual remains ({objectName})");
                }
            }

            if (TryGetCpsExplanationSceneAssetPath(definition.stepId, out string expectedScenePath))
            {
                Texture2D expectedTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(expectedScenePath);
                if (expectedTexture == null)
                {
                    issues.Add($"{definition.stepId}: missing high-resolution explanation image ({expectedScenePath})");
                }
                else if (expectedTexture.width < 1400 || expectedTexture.height < 700)
                {
                    issues.Add($"{definition.stepId}: explanation image is only {expectedTexture.width}x{expectedTexture.height}; expected at least 1400x700");
                }

                Transform sceneTransform = prefab.transform.Find("TeachingBody/Content/ExplanationScene/SceneImage");
                RawImage sceneImage = sceneTransform == null ? null : sceneTransform.GetComponent<RawImage>();
                if (sceneImage == null)
                {
                    issues.Add($"{definition.stepId}: primary explanation image is missing");
                }
                else
                {
                    explanationSceneCount++;
                    if (expectedTexture != null && sceneImage.texture != expectedTexture)
                    {
                        issues.Add($"{definition.stepId}: primary explanation image uses the wrong texture");
                    }

                    Rect actualUv = sceneImage.uvRect;
                    if (Mathf.Abs(actualUv.x) > 0.0001f
                        || Mathf.Abs(actualUv.y) > 0.0001f
                        || Mathf.Abs(actualUv.width - 1f) > 0.0001f
                        || Mathf.Abs(actualUv.height - 1f) > 0.0001f)
                    {
                        issues.Add($"{definition.stepId}: primary explanation image must use the full high-resolution texture");
                    }
                }
            }
        }

        ValidateCpsComparisonOrder(orderById, issues);
        if (explanationSceneCount != ExpectedCpsExplanationScreenCount)
        {
            issues.Add($"primary explanation scene count is {explanationSceneCount}, expected {ExpectedCpsExplanationScreenCount}");
        }
        if (dialogueLineCount != ExpectedCpsDialogueLineCount)
        {
            issues.Add($"screen-context dialogue line count {dialogueLineCount} != {ExpectedCpsDialogueLineCount}");
        }
        if (playerLineCount != ExpectedCpsPlayerLineCount)
        {
            issues.Add($"screen-context player line count {playerLineCount} != {ExpectedCpsPlayerLineCount}");
        }

        if (issues.Count == 0)
        {
            return $"CPS teaching screens: {existing}/{ExpectedCpsScreenCount} prefabs valid.";
        }

        StringBuilder builder = new StringBuilder();
        builder.Append($"CPS teaching screens: {existing}/{ExpectedCpsScreenCount} prefabs found; {issues.Count} issue(s).");
        for (int i = 0; i < issues.Count; i++)
        {
            builder.AppendLine();
            builder.Append("- ");
            builder.Append(issues[i]);
        }

        return builder.ToString();
    }

    private static void ValidateCpsDefinition(CpsScreenDefinition definition, int index, List<string> issues)
    {
        if (string.IsNullOrWhiteSpace(definition.submoduleFolder))
        {
            issues.Add($"{definition.stepId}: no submodule folder");
        }

        if (definition.stepId != definition.stepId.ToLowerInvariant())
        {
            issues.Add($"{definition.stepId}: step id must be lower-case");
        }

        if (string.IsNullOrWhiteSpace(definition.title) || string.IsNullOrWhiteSpace(definition.subtitle))
        {
            issues.Add($"{definition.stepId}: title or subtitle is empty");
        }

        if (definition.stepId.EndsWith("_comparison", StringComparison.Ordinal)
            && definition.layout != CpsLayout.ComparisonTable)
        {
            issues.Add($"{definition.stepId}: comparison screen must use ComparisonTable layout");
        }

        if (definition.layout != CpsLayout.ComparisonTable)
        {
            return;
        }

        CpsTableDefinition table = definition.table;
        if (table == null || table.headers == null || table.headers.Length < 2 || table.rows == null || table.rows.Length == 0)
        {
            issues.Add($"{definition.stepId}: comparison table is incomplete");
            return;
        }

        if (table.columnWeights == null || table.columnWeights.Length != table.headers.Length)
        {
            issues.Add($"{definition.stepId}: column weight count does not match headers");
        }

        for (int row = 0; row < table.rows.Length; row++)
        {
            int cellCount = table.rows[row]?.cells?.Length ?? 0;
            if (cellCount != table.headers.Length)
            {
                issues.Add($"{definition.stepId}: row {row} has {cellCount} cells for {table.headers.Length} headers");
            }
        }

        _ = index;
    }

    private static void ValidateCpsComparisonOrder(Dictionary<string, int> orderById, List<string> issues)
    {
        string[][] sequences =
        {
            new[] { "cps_overview_loop", "cps_overview_embedded", "cps_overview_iot", "cps_overview_comparison" },
            new[] { "cps_continuous_intro", "cps_discrete_intro", "cps_continuous_discrete_comparison" },
            new[] { "cps_fsm_moore", "cps_fsm_mealy", "cps_fsm_moore_mealy_comparison" },
            new[] { "cps_numbers_unsigned", "cps_numbers_twos_complement", "cps_numbers_floating_point", "cps_numbers_comparison" },
            new[] { "cps_interfaces_parallel", "cps_interfaces_serial", "cps_interfaces_serial_parallel_comparison" },
            new[] { "cps_timers_counter_modes", "cps_timers_mode_comparison" },
            new[] { "cps_interrupts_polling", "cps_interrupts_irq", "cps_interrupts_polling_irq_comparison" },
            new[] { "cps_reliability_unused_state_codes", "cps_reliability_parity_error_codes", "cps_reliability_tmr", "cps_reliability_fail_safe" },
            new[] { "cps_testing_simulation", "cps_testing_hil", "cps_testing_simulation_hil_comparison" }
        };

        for (int sequence = 0; sequence < sequences.Length; sequence++)
        {
            int previous = -1;
            for (int item = 0; item < sequences[sequence].Length; item++)
            {
                string stepId = sequences[sequence][item];
                if (!orderById.TryGetValue(stepId, out int current))
                {
                    issues.Add($"comparison sequence missing definition: {stepId}");
                    continue;
                }

                if (current <= previous)
                {
                    issues.Add($"comparison sequence is out of order at {stepId}");
                }

                previous = current;
            }
        }
    }

    private static void ValidateCpsPrefab(string path, CpsScreenDefinition definition, List<string> issues)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            TeachingFullScreenPage page = root.GetComponent<TeachingFullScreenPage>();
            if (page == null || page.stepId != definition.stepId)
            {
                issues.Add($"{definition.stepId}: missing or mismatched TeachingFullScreenPage.stepId");
            }
            else
            {
                if (!Approximately(page.designSize, DesignSize) || !page.useUniformRuntimeScale || !page.hideBuiltInSubtitle)
                {
                    issues.Add($"{definition.stepId}: root design canvas settings do not match 1360x884 uniform full-screen layout");
                }
            }

            RectTransform titleRect = FindDirectChildRect(root.transform, "Title");
            RectTransform subtitleRect = FindDirectChildRect(root.transform, "Subtitle");
            if (titleRect == null || titleRect.anchorMin.y < 0.92f || subtitleRect == null || subtitleRect.anchorMin.y < 0.86f)
            {
                issues.Add($"{definition.stepId}: compact title/subtitle layout is missing");
            }

            if (TryGetCpsExplanationSceneAssetPath(definition.stepId, out _)
                && root.transform.Find("TeachingBody/Content/ExplanationScene/SceneImage") == null)
            {
                issues.Add($"{definition.stepId}: generated explanation scene is missing");
            }

            TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                TMP_Text text = texts[i];
                if (text.fontSizeMin < 19.5f)
                {
                    issues.Add($"{definition.stepId}/{text.name}: fontSizeMin {text.fontSizeMin:0.#} is below 20");
                }

                Vector2 size = GetReferenceSize(text.rectTransform);
                if (size.x <= 1f || size.y <= 1f)
                {
                    continue;
                }

                Vector2 preferred = text.GetPreferredValues(text.text, Mathf.Max(1f, size.x - 8f), 0f);
                if (preferred.y > size.y + 10f && text.fontSizeMin >= text.fontSizeMax - 0.1f)
                {
                    issues.Add($"{definition.stepId}/{text.name}: fixed-size text height {preferred.y:0.#} exceeds rect {size.y:0.#}");
                }
            }

            RectTransform[] rectTransforms = root.GetComponentsInChildren<RectTransform>(true);
            for (int i = 0; i < rectTransforms.Length; i++)
            {
                RectTransform arrowRect = rectTransforms[i];
                if (!TryGetCpsFlowLineForArrowHead(arrowRect, out RectTransform lineRect))
                {
                    continue;
                }

                if (arrowRect.GetComponent<TeachingArrowHeadGraphic>() == null)
                {
                    issues.Add($"{definition.stepId}/{arrowRect.name}: flow endpoint must use TeachingArrowHeadGraphic");
                    continue;
                }

                float angleDelta = Mathf.Abs(Mathf.DeltaAngle(arrowRect.localEulerAngles.z, lineRect.localEulerAngles.z));
                if (angleDelta > 0.5f)
                {
                    issues.Add($"{definition.stepId}/{arrowRect.name}: arrow direction differs from its flow line by {angleDelta:0.#} degrees");
                }
            }

            ValidateCpsHybridResetMapAnimation(root, definition, issues);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static bool TryGetCpsTeachingScreenPrefabFolder(string stepId, out string folder)
    {
        folder = null;
        if (string.IsNullOrWhiteSpace(stepId))
        {
            return false;
        }

        for (int i = 0; i < CpsScreens.Length; i++)
        {
            CpsScreenDefinition definition = CpsScreens[i];
            if (definition != null && definition.stepId == stepId)
            {
                folder = GetCpsTeachingScreenFolder(definition);
                return true;
            }
        }

        return false;
    }

    private static string GetCpsTeachingScreenFolder(CpsScreenDefinition definition)
    {
        return $"{Level4CpsFolder}/{definition.submoduleFolder}";
    }

    private static string GetCpsPrefabPath(CpsScreenDefinition definition)
    {
        return $"{GetCpsTeachingScreenFolder(definition)}/{definition.stepId}.prefab";
    }

    private static CpsScreenDefinition Cards(string stepId, string folder, string title, string subtitle, string footer, params CpsCardDefinition[] cards)
    {
        return Diagram(stepId, folder, title, subtitle, CpsLayout.Cards, footer, cards);
    }

    private static CpsScreenDefinition Diagram(string stepId, string folder, string title, string subtitle, CpsLayout layout, string footer, params CpsCardDefinition[] cards)
    {
        return new CpsScreenDefinition
        {
            stepId = stepId,
            submoduleFolder = folder,
            title = title,
            subtitle = subtitle,
            layout = layout,
            cards = cards,
            footer = footer
        };
    }

    private static CpsScreenDefinition Comparison(
        string stepId,
        string folder,
        string title,
        string subtitle,
        string footer,
        string[] headers,
        float[] columnWeights,
        params CpsTableRowDefinition[] rows)
    {
        return new CpsScreenDefinition
        {
            stepId = stepId,
            submoduleFolder = folder,
            title = title,
            subtitle = subtitle,
            layout = CpsLayout.ComparisonTable,
            table = new CpsTableDefinition
            {
                headers = headers,
                columnWeights = columnWeights,
                rows = rows
            },
            footer = footer
        };
    }

    private static CpsCardDefinition Card(string title, string detail, Color accent)
    {
        return new CpsCardDefinition { title = title, detail = detail, accent = accent };
    }

    private static CpsTableRowDefinition Row(Color accent, params string[] cells)
    {
        return new CpsTableRowDefinition { cells = cells, accent = accent };
    }

    private static bool TryGetCpsExplanationSceneAssetPath(string stepId, out string assetPath)
    {
        for (int i = 0; i < CpsExplanationStepIds.Length; i++)
        {
            if (string.Equals(stepId, CpsExplanationStepIds[i], StringComparison.Ordinal))
            {
                assetPath = GetCpsExplanationSceneAssetPath(stepId);
                return true;
            }
        }

        assetPath = null;
        return false;
    }

    private static string GetCpsExplanationSceneAssetPath(string stepId)
    {
        if (string.Equals(stepId, "cps_fsm_mealy", StringComparison.Ordinal))
        {
            // Use a versioned asset path so Unity cannot retain the damaged import cache
            // produced while the original Mealy texture was being overwritten.
            return CpsExplanationSceneFolder + "/cps_fsm_mealy_output_scene.png";
        }

        return CpsExplanationSceneFolder + "/" + stepId + "_scene.png";
    }

    private static bool TryGetCpsFlowLineForArrowHead(RectTransform arrowRect, out RectTransform lineRect)
    {
        lineRect = null;
        if (arrowRect == null
            || arrowRect.parent == null
            || !arrowRect.name.EndsWith(CpsFlowArrowHeadSuffix, StringComparison.Ordinal))
        {
            return false;
        }

        string lineName = arrowRect.name.Substring(0, arrowRect.name.Length - CpsFlowArrowHeadSuffix.Length);
        Transform line = arrowRect.parent.Find(lineName);
        lineRect = line as RectTransform;
        return lineRect != null && lineRect.GetComponent<Image>() != null;
    }
    private static CpsHighlightPageSpec[] BuildCpsHighlightPageSpecs()
    {
        return new[]
        {
            CpsP("cps_overview_loop",
                new[]
                {
                    CpsR("process", "Physical process", "Explanation_0"),
                    CpsR("sensors", "Sensors", "Explanation_1"),
                    CpsR("controller", "Controller", "Explanation_2"),
                    CpsR("actuators", "Actuators", "Explanation_3"),
                    CpsRS("feedback", "Closed feedback path", "SceneImage", new Vector2(0.10f, 0.04f), new Vector2(0.90f, 0.30f))
                },
                new[]
                {
                    CpsB("76cdfed63f17", "process", "sensors", "controller", "actuators"),
                    CpsB("2d46dd8b13a7", "feedback")
                }),

            CpsP("cps_overview_embedded",
                new[]
                {
                    CpsR("focus", "Embedded-system focus", "Explanation_0"),
                    CpsR("boundary", "Typical embedded boundary", "Explanation_1"),
                    CpsR("example", "Embedded-system example", "Explanation_2")
                },
                new[] { CpsB("8443c1533d53", "focus", "boundary", "example") }),

            CpsP("cps_overview_iot",
                new[]
                {
                    CpsR("focus", "IoT focus", "Explanation_0"),
                    CpsR("response", "Typical IoT response", "Explanation_1"),
                    CpsR("example", "IoT example", "Explanation_2")
                },
                new[] { CpsB("f27a44c34806", "focus", "response", "example") }),

            CpsP("cps_overview_comparison",
                new[]
                {
                    CpsR("cps", "CPS column", "Header_1", "suffix:_Cell_1"),
                    CpsR("embedded", "Embedded-system column", "Header_2", "suffix:_Cell_2"),
                    CpsR("iot", "IoT column", "Header_3", "suffix:_Cell_3")
                },
                new[]
                {
                    CpsB("deb13a848774", "cps", "embedded", "iot"),
                    CpsB("35b1ca0c78c4", "cps", "embedded", "iot")
                }),

            CpsP("cps_5c_levels",
                new[]
                {
                    CpsR("connection", "I Smart Connection", "Concept_0"),
                    CpsR("information", "II Data-to-Information", "Concept_1"),
                    CpsR("cyber", "III Cyber", "Concept_2"),
                    CpsR("cognition", "IV Cognition", "Concept_3"),
                    CpsR("configuration", "V Configuration", "Concept_4")
                },
                new[]
                {
                    CpsB("92845c47c697", "connection", "information", "cyber", "cognition", "configuration"),
                    CpsB("0a2e0f61affd", "connection"),
                    CpsB("cca255693595", "information"),
                    CpsB("2e7eb5d82e7c", "cyber"),
                    CpsB("c6c6c98c642c", "cognition"),
                    CpsB("69f3f345e598", "configuration"),
                    CpsB("8ca908810688", "connection", "information", "cyber", "cognition", "configuration")
                }),

            CpsP("cps_5c_pyramid",
                new[]
                {
                    CpsR("connection", "I Smart Connection", "Level_1"),
                    CpsR("information", "II Data-to-Information", "Level_2"),
                    CpsR("cyber", "III Cyber", "Level_3"),
                    CpsR("cognition", "IV Cognition", "Level_4"),
                    CpsR("configuration", "V Configuration", "Level_5"),
                    CpsR("dependency", "Increasing capability and dependency", "Direction")
                },
                new[]
                {
                    CpsB("7085a6050b47", "connection", "information", "cyber", "cognition", "configuration", "dependency"),
                    CpsB("260c2a4da1d7", "connection", "information", "cyber", "cognition", "configuration")
                }),

            CpsP("cps_continuous_intro",
                new[]
                {
                    CpsR("signal", "Continuous signal", "ContinuousChart"),
                    CpsR("value", "Continuous value", "StripCard_0"),
                    CpsR("time", "Continuous time", "StripCard_1")
                },
                new[] { CpsB("764754022c03", "signal", "value", "time") }),

            CpsP("cps_discrete_intro",
                new[]
                {
                    CpsR("samples", "Sampled and quantized signal", "DiscreteChart"),
                    CpsR("sampled_time", "Sampled time", "StripCard_0"),
                    CpsR("quantized_value", "Quantized value", "StripCard_1")
                },
                new[]
                {
                    CpsB("ba71c78c829c", "samples", "sampled_time", "quantized_value"),
                    CpsB("0d5e7098f67a", "samples")
                }),

            CpsP("cps_continuous_discrete_comparison",
                new[]
                {
                    CpsR("continuous", "Continuous column", "Header_1", "suffix:_Cell_1"),
                    CpsR("discrete", "Discrete column", "Header_2", "suffix:_Cell_2")
                },
                new[]
                {
                    CpsB("a3619830d091", "continuous", "discrete"),
                    CpsB("a79d7c7e8f95", "continuous", "discrete")
                }),

            CpsP("cps_sampling_quantization_aliasing",
                new[]
                {
                    CpsR("sampling", "Sampling", "Explanation_0"),
                    CpsR("quantization", "Quantization", "Explanation_1"),
                    CpsR("aliasing", "Aliasing", "Explanation_2")
                },
                new[]
                {
                    CpsB("9baa0e4e5856", "sampling", "quantization"),
                    CpsB("eeafe7f0487d", "sampling"),
                    CpsB("62f9a68e1764", "aliasing")
                }),

            CpsP("cps_fsm_elements",
                new[]
                {
                    CpsR("state", "State", "Explanation_0"),
                    CpsR("input", "Input", "Explanation_1"),
                    CpsR("transition", "Transition", "Explanation_2"),
                    CpsR("output", "Output", "Explanation_3")
                },
                new[]
                {
                    CpsB("d6b18ef0aad2", "state", "input", "transition"),
                    CpsB("6385db2369df", "state", "transition", "output")
                }),

            CpsP("cps_fsm_traffic_light_example",
                new[]
                {
                    CpsR("states", "Traffic-light states", "Explanation_0"),
                    CpsR("input", "Timed input", "Explanation_1"),
                    CpsR("transitions", "Legal transitions", "Explanation_2"),
                    CpsR("outputs", "Lamp outputs", "Explanation_3")
                },
                new[] { CpsB("2ddc7790c9d9", "states", "input", "transitions", "outputs") }),

            CpsP("cps_fsm_moore",
                new[]
                {
                    CpsR("rule", "Moore output rule", "Explanation_0"),
                    CpsR("strength", "Stable state output", "Explanation_1"),
                    CpsR("example", "Moore motor example", "Explanation_2")
                },
                new[]
                {
                    CpsB("f1978d31d7c9", "rule", "strength", "example"),
                    CpsB("2ae71318b24b", "rule")
                }),

            CpsP("cps_fsm_mealy",
                new[]
                {
                    CpsR("rule", "Mealy output rule", "Explanation_0"),
                    CpsR("strength", "Immediate input response", "Explanation_1"),
                    CpsR("caution", "Input timing caution", "Explanation_2")
                },
                new[]
                {
                    CpsB("b20f7262ea51", "rule", "strength", "caution"),
                    CpsB("b86c425a4ef1", "rule")
                }),

            CpsP("cps_fsm_moore_mealy_comparison",
                new[]
                {
                    CpsR("depends", "Output dependency row", "prefix:Row_0_Cell_"),
                    CpsR("changes", "Output timing row", "prefix:Row_1_Cell_"),
                    CpsR("notation", "Graph notation row", "prefix:Row_2_Cell_")
                },
                new[]
                {
                    CpsB("4c2db849d314", "depends"),
                    CpsB("d0a7e38f08ac", "changes"),
                    CpsB("92eb67d10561", "notation")
                }),

            CpsP("cps_hybrid_automaton",
                new[]
                {
                    CpsR("modes", "Discrete modes", "WaitMode", "CoolMode"),
                    CpsR("dynamics", "Continuous dynamics", "TemperatureDynamics"),
                    CpsR("guards", "Transition guards", "HotGuard", "CoolGuard", "WaitToCool", "CoolToWait")
                },
                new[]
                {
                    CpsB("2bde4ca400a2", "modes", "dynamics"),
                    CpsB("7c9cf32cc6d9", "guards")
                }),

            CpsP("cps_hysteresis_thresholds",
                new[]
                {
                    CpsR("single", "Single noisy threshold", "SingleThreshold"),
                    CpsR("hysteresis", "Hysteresis band", "HysteresisBand")
                },
                new[]
                {
                    CpsB("ba70a58aadeb", "single"),
                    CpsB("ce11134175e9", "hysteresis")
                }),

            CpsP("cps_hybrid_hysteresis_summary",
                new[]
                {
                    CpsR("hybrid_parts", "Hybrid model parts", "HybridParts"),
                    CpsR("reset_map", "Reset-map example", "ResetMap")
                },
                new[]
                {
                    CpsB("3193267f07fc", "hybrid_parts"),
                    CpsB("79d6c45ccb15", "reset_map")
                }),

            CpsP("cps_von_neumann_architecture",
                new[]
                {
                    CpsR("cpu", "CPU", "Explanation_0"),
                    CpsR("memory", "Shared program and data memory", "Explanation_1"),
                    CpsR("io", "Input and output", "Explanation_2"),
                    CpsRS("buses", "Shared address, data, and control buses", "SceneImage", new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.48f))
                },
                new[]
                {
                    CpsB("fed53e8836d6", "cpu", "memory", "io"),
                    CpsB("b40033e65621", "buses")
                }),

            CpsP("cps_von_neumann_cycle_bottleneck",
                new[]
                {
                    CpsR("fetch", "Fetch", "Explanation_0"),
                    CpsR("decode", "Decode", "Explanation_1"),
                    CpsR("execute", "Execute", "Explanation_2"),
                    CpsR("store", "Store and advance", "Explanation_3"),
                    CpsRS("shared_path", "Shared instruction and data path", "SceneImage", new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.30f))
                },
                new[]
                {
                    CpsB("da08ba2c3acb", "fetch"),
                    CpsB("2abf0627a89c", "decode"),
                    CpsB("7bcd0b67e63f", "execute"),
                    CpsB("cbc5fd6c2562", "store"),
                    CpsB("947fbb2f1fc3", "shared_path")
                }),

            CpsP("cps_numbers_unsigned",
                new[]
                {
                    CpsR("bits", "Unsigned bit field", "BitRepresentation"),
                    CpsR("range", "UINT8 range", "Range", "StripCard_0"),
                    CpsR("example", "Unsigned example", "StripCard_1")
                },
                new[]
                {
                    CpsB("2ee97c8b6e17", "bits", "range"),
                    CpsB("76239cb41316", "bits", "range", "example")
                }),

            CpsP("cps_numbers_twos_complement",
                new[]
                {
                    CpsR("positive", "Positive signed example", "Explanation_0"),
                    CpsR("negative", "Negative signed example", "Explanation_1")
                },
                new[]
                {
                    CpsB("4e06eecc1b61", "positive", "negative"),
                    CpsB("c70c1f9867af", "positive", "negative"),
                    CpsB("e6fb804ea39e", "positive", "negative")
                }),

            CpsP("cps_numbers_floating_point",
                new[]
                {
                    CpsR("sign", "Sign field", "Sign", "StripCard_0"),
                    CpsR("exponent", "Exponent field", "Exponent", "StripCard_1"),
                    CpsR("fraction", "Fraction field", "Fraction", "StripCard_2"),
                    CpsR("formula", "Floating-point formula", "Formula")
                },
                new[] { CpsB("7d66dc4b524b", "sign", "exponent", "fraction", "formula") }),

            CpsP("cps_numbers_comparison",
                new[]
                {
                    CpsR("best_for", "Best-for row", "prefix:Row_0_Cell_"),
                    CpsR("strength", "Strength row", "prefix:Row_1_Cell_"),
                    CpsR("limit", "Limit row", "prefix:Row_2_Cell_"),
                    CpsR("example", "CPS-example row", "prefix:Row_3_Cell_")
                },
                new[]
                {
                    CpsB("a476863dfa94", "best_for"),
                    CpsB("6535e8de85d6", "strength"),
                    CpsB("b86d6921a4c7", "limit"),
                    CpsB("2c236e57166e", "example")
                }),

            CpsP("cps_numbers_overflow_safety",
                new[]
                {
                    CpsR("unsigned_wrap", "Unsigned wraparound", "Explanation_0"),
                    CpsR("signed_wrap", "Signed overflow", "Explanation_1"),
                    CpsR("physical_risk", "Physical overflow risk", "Explanation_2")
                },
                new[]
                {
                    CpsB("d09273ac7399", "unsigned_wrap"),
                    CpsB("30da8ba163a1", "signed_wrap", "physical_risk"),
                    CpsB("daff3b1b0167", "unsigned_wrap", "signed_wrap", "physical_risk")
                }),

            CpsP("cps_interfaces_parallel",
                new[]
                {
                    CpsR("parallel_bus", "Parallel data bus", "Source", "Target", "prefix:DataBit_"),
                    CpsR("pin_cost", "Pin and skew cost", "PinNote")
                },
                new[] { CpsB("b21c6721e668", "parallel_bus", "pin_cost") }),

            CpsP("cps_interfaces_serial",
                new[]
                {
                    CpsR("serial_stream", "Serial bit stream", "Source", "Target", "SerialWire", "prefix:FrameField_", "TimeLabel"),
                    CpsR("wire_benefit", "Serial wiring benefit", "WireBenefit")
                },
                new[] { CpsB("d163f56973aa", "serial_stream", "wire_benefit") }),

            CpsP("cps_interfaces_serial_parallel_comparison",
                new[]
                {
                    CpsR("parallel", "Parallel-interface column", "Header_1", "suffix:_Cell_1"),
                    CpsR("serial", "Serial-interface column", "Header_2", "suffix:_Cell_2")
                },
                new[]
                {
                    CpsB("edfee6c94086", "parallel"),
                    CpsB("3e1d309d51da", "serial")
                }),

            CpsP("cps_interfaces_async_spi",
                new[]
                {
                    CpsR("async", "Asynchronous serial frame", "AsyncSerial", "prefix:Frame_", "FrameLegend"),
                    CpsR("spi_clock_data", "SPI clock and data lines", "Master", "prefix:SCLK", "prefix:MOSI", "prefix:MISO"),
                    CpsR("chip_select", "Per-slave chip select", "prefix:CS"),
                    CpsR("full_duplex", "SPI full duplex", "FullDuplex")
                },
                new[]
                {
                    CpsB("1b673dbdd665", "async"),
                    CpsB("3427c29567f2", "async"),
                    CpsB("05207ed58a19", "spi_clock_data"),
                    CpsB("2bf9287d36e7", "chip_select"),
                    CpsB("c8348b5728d0", "full_duplex", "spi_clock_data")
                }),

            CpsP("cps_timers_counter_modes",
                new[]
                {
                    CpsR("counter", "Clock-driven counter", "ClockCounter"),
                    CpsR("one_shot", "One-shot mode", "OneShot"),
                    CpsR("auto_reload", "Auto-reload mode", "AutoReload")
                },
                new[]
                {
                    CpsB("575cd442f99a", "counter", "one_shot"),
                    CpsB("254018bb6d94", "auto_reload")
                }),

            CpsP("cps_timers_mode_comparison",
                new[]
                {
                    CpsR("one_shot", "One-shot column", "Header_1", "suffix:_Cell_1"),
                    CpsR("auto_reload", "Auto-reload column", "Header_2", "suffix:_Cell_2")
                },
                new[] { CpsB("1c6e04284451", "one_shot", "auto_reload") }),

            CpsP("cps_timers_capture_compare_pwm",
                new[]
                {
                    CpsR("capture", "Input capture", "InputCapture"),
                    CpsR("compare", "Output compare", "OutputCompare"),
                    CpsR("pwm", "Pulse-width modulation", "Pwm")
                },
                new[]
                {
                    CpsB("b609b33f4e59", "capture"),
                    CpsB("00f10661cc86", "compare"),
                    CpsB("d818e87c59be", "capture", "compare", "pwm"),
                    CpsB("ae94b5f34eed", "capture", "compare", "pwm")
                }),

            CpsP("cps_interrupts_polling",
                new[]
                {
                    CpsR("polling_loop", "Polling loop", "prefix:Poll_", "ReadToCheck", "CheckToWork", "WorkToRepeat", "RepeatLeft", "RepeatUp"),
                    CpsR("waiting_event", "Event waiting for attention", "WaitingEvent")
                },
                new[]
                {
                    CpsB("12f62fe2953a", "polling_loop"),
                    CpsB("e94cd0ef65b4", "waiting_event")
                }),

            CpsP("cps_interrupts_irq",
                new[]
                {
                    CpsR("request", "Interrupt request", "Lifecycle_0"),
                    CpsR("save", "Save context", "Lifecycle_1"),
                    CpsR("isr", "Run ISR", "Lifecycle_2"),
                    CpsR("resume", "Restore and resume", "Lifecycle_3")
                },
                new[]
                {
                    CpsB("4d2e5b4863a4", "request"),
                    CpsB("231eb0d0709f", "request"),
                    CpsB("b48ef5022b85", "request", "save", "isr"),
                    CpsB("8d130220ff6b", "resume")
                }),

            CpsP("cps_interrupts_polling_irq_comparison",
                new[]
                {
                    CpsR("polling", "Polling column", "Header_1", "suffix:_Cell_1"),
                    CpsR("interrupt", "Interrupt column", "Header_2", "suffix:_Cell_2")
                },
                new[] { CpsB("ae015d4b221c", "polling", "interrupt") }),

            CpsP("cps_interrupts_architectures",
                new[]
                {
                    CpsR("reactive", "Reactive design", "Explanation_0"),
                    CpsR("timer_triggered", "Timer-triggered design", "Explanation_1"),
                    CpsR("vectored", "Vectored interrupt controller", "Explanation_2")
                },
                new[]
                {
                    CpsB("8d4ec89a8820", "reactive"),
                    CpsB("5fcf4ee6e0b8", "timer_triggered"),
                    CpsB("8723b21db0c2", "reactive"),
                    CpsB("1be5bb667cb3", "reactive", "timer_triggered"),
                    CpsB("3c2a5cee7f5f", "vectored")
                }),

            CpsP("cps_reliability_unused_state_codes",
                new[]
                {
                    CpsR("valid", "Valid FSM states", "Explanation_0"),
                    CpsR("illegal", "Illegal state code", "Explanation_1"),
                    CpsR("detector", "Illegal-code detector", "Explanation_2"),
                    CpsR("recovery", "Defined safe recovery", "Explanation_3")
                },
                new[]
                {
                    CpsB("724233a2a1ff", "illegal", "detector", "recovery"),
                    CpsB("883d80a50d3e", "valid", "illegal", "recovery")
                }),

            CpsP("cps_reliability_parity_error_codes",
                new[]
                {
                    CpsR("data", "Data word", "Explanation_0"),
                    CpsR("parity", "Parity bit", "Explanation_1"),
                    CpsR("mismatch", "Parity mismatch", "Explanation_2", "OneBitFlipFrame"),
                    CpsR("response", "Defined error response", "Explanation_3")
                },
                new[]
                {
                    CpsB("5cac1262cf24", "data", "parity", "mismatch"),
                    CpsB("5c078526b29b", "parity", "mismatch", "response")
                }),

            CpsP("cps_reliability_tmr",
                new[]
                {
                    CpsR("replica_a", "Replica A", "Explanation_0"),
                    CpsR("replica_b", "Replica B", "Explanation_1"),
                    CpsR("replica_c", "Replica C", "Explanation_2"),
                    CpsR("voter", "Two-of-three voter", "Explanation_3")
                },
                new[] { CpsB("464b0a5d25e7", "replica_a", "replica_b", "replica_c", "voter") }),

            CpsP("cps_reliability_fail_safe",
                new[]
                {
                    CpsR("loss", "Loss of trust", "Explanation_0"),
                    CpsR("monitor", "Fault monitor", "Explanation_1"),
                    CpsR("action", "Safe action", "Explanation_2"),
                    CpsR("safe_state", "Predefined safe state", "Explanation_3")
                },
                new[]
                {
                    CpsB("593a1493aa9f", "loss", "monitor", "action", "safe_state"),
                    CpsB("d3d948ed0a6d", "loss", "monitor", "action", "safe_state")
                }),

            CpsP("cps_requirements_dimensions",
                new[]
                {
                    CpsR("deadline", "Response deadline", "StripCard_0"),
                    CpsR("sampling", "Sampling rate", "StripCard_1"),
                    CpsR("accuracy", "Accuracy", "StripCard_2"),
                    CpsR("range", "Numeric range", "StripCard_3"),
                    CpsR("conditions", "Quantity, limit, and condition", "Dimensions")
                },
                new[]
                {
                    CpsB("e21565dab2bc", "deadline", "sampling", "accuracy", "range", "conditions"),
                    CpsB("fe900556892b", "deadline"),
                    CpsB("fb4d48ba6b20", "sampling"),
                    CpsB("e106a7390352", "accuracy"),
                    CpsB("92b005bae50b", "range"),
                    CpsB("cb56add98a44", "conditions")
                }),

            CpsP("cps_requirements_autonomy_safety",
                new[]
                {
                    CpsR("monitor", "Monitor", "Explanation_0"),
                    CpsR("advise", "Advise", "Explanation_1"),
                    CpsR("auto_act", "Auto-act", "Explanation_2"),
                    CpsR("fail_safe", "Fail-safe", "Explanation_3")
                },
                new[]
                {
                    CpsB("4ff88dddbe42", "monitor", "advise", "auto_act", "fail_safe"),
                    CpsB("cdbd09383ac7", "monitor"),
                    CpsB("b358de36f3a9", "advise"),
                    CpsB("153376db7832", "auto_act"),
                    CpsB("ce089fc65ebb", "fail_safe"),
                    CpsB("a41cfe18b4f5", "monitor", "advise", "auto_act", "fail_safe")
                }),

            CpsP("cps_requirements_need_to_spec",
                new[]
                {
                    CpsR("sampling", "Vibration sampling requirement", "prefix:Row_0_Cell_"),
                    CpsR("deadline", "Decision deadline", "prefix:Row_1_Cell_"),
                    CpsR("accuracy", "Position accuracy", "prefix:Row_2_Cell_"),
                    CpsR("range", "Counter range", "prefix:Row_3_Cell_"),
                    CpsR("safe_stop", "Sensor-loss safe stop", "prefix:Row_4_Cell_")
                },
                new[]
                {
                    CpsB("2f896c6ef604", "sampling"),
                    CpsB("e321cc7618b2", "deadline"),
                    CpsB("1f1c01b18bc4", "accuracy"),
                    CpsB("c5670e983805", "range"),
                    CpsB("ca66e5052a9e", "safe_stop")
                }),

            CpsP("cps_testing_evidence_methods",
                new[]
                {
                    CpsR("traceability", "Requirement-to-evidence traceability", "Traceability", "prefix:Evidence_"),
                    CpsR("logic", "Logic testing", "StripCard_0"),
                    CpsR("timing", "Timing testing", "StripCard_1"),
                    CpsR("range", "Range testing", "StripCard_2"),
                    CpsR("fault", "Fault injection", "StripCard_3")
                },
                new[]
                {
                    CpsB("f5df2364565a", "traceability"),
                    CpsB("d46279e80263", "logic"),
                    CpsB("26ea1162d63e", "timing"),
                    CpsB("72dd9b01899b", "range"),
                    CpsB("a7f57dca557c", "fault"),
                    CpsB("0d7588d61afd", "traceability")
                }),

            CpsP("cps_testing_simulation",
                new[]
                {
                    CpsR("model", "Software model", "Explanation_0"),
                    CpsR("strength", "Simulation strength", "Explanation_1"),
                    CpsR("limit", "Simulation limitation", "Explanation_2")
                },
                new[] { CpsB("a1398ba036da", "model", "strength", "limit") }),

            CpsP("cps_testing_hil",
                new[]
                {
                    CpsR("real", "Real controller", "Explanation_0"),
                    CpsR("simulated", "Simulated plant", "Explanation_1"),
                    CpsR("evidence", "Measured evidence", "Explanation_2"),
                    CpsR("closed_loop", "Closed-loop HIL relationship", "Explanation_3")
                },
                new[] { CpsB("1ea83f6e2c8c", "real", "simulated", "evidence", "closed_loop") }),

            CpsP("cps_testing_simulation_hil_comparison",
                new[]
                {
                    CpsR("simulation", "Simulation column", "Header_1", "suffix:_Cell_1"),
                    CpsR("hil", "Hardware-in-the-Loop column", "Header_2", "suffix:_Cell_2")
                },
                new[]
                {
                    CpsB("9f96068890a2", "simulation"),
                    CpsB("776d0e261403", "hil"),
                    CpsB("9bb97f61bd03", "simulation", "hil"),
                    CpsB("ae9031320aea", "simulation", "hil")
                }),

            CpsP("cps_system_final_intro",
                new[]
                {
                    CpsR("process", "Physical process", "LoopNode_0"),
                    CpsR("sensor", "Sensor and ADC", "LoopNode_1"),
                    CpsR("controller", "Controller", "LoopNode_2"),
                    CpsR("actuator", "Driver and actuator", "LoopNode_3"),
                    CpsR("feedback", "Physical feedback path", "FeedbackDown", "FeedbackAcross", "FeedbackUp", "FeedbackLabel"),
                    CpsR("timer", "Timer and clock", "TimerNode", "TimerToSensor", "TimerToController")
                },
                new[]
                {
                    CpsB("770f74e64d88", "process", "sensor", "controller", "actuator"),
                    CpsB("89e71b85a493", "feedback", "timer")
                })
        };
    }
    private static void ValidateCpsDialogueHighlights(
        CpsScreenDefinition definition,
        GameObject prefab,
        List<string> issues,
        HashSet<string> globalLineIds,
        ref int totalLineCount,
        ref int playerLineCount)
    {
        IReadOnlyList<DialogueHighlightYarnLine> lines = DialogueHighlightYarnIndex.GetLines(definition.stepId);
        totalLineCount += lines.Count;
        HashSet<string> currentLineIds = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> playerLineIds = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < lines.Count; i++)
        {
            DialogueHighlightYarnLine line = lines[i];
            string normalizedLineId = NormalizeCpsHighlightLineId(line.LineId);
            if (string.IsNullOrWhiteSpace(normalizedLineId))
            {
                issues.Add(definition.stepId + $": dialogue line {i} has no stable #line ID");
                continue;
            }

            currentLineIds.Add(normalizedLineId);
            if (!globalLineIds.Add(normalizedLineId))
            {
                issues.Add(definition.stepId + ": duplicate dialogue line ID " + normalizedLineId);
            }
            if (string.Equals(line.Speaker, "You", StringComparison.OrdinalIgnoreCase))
            {
                playerLineCount++;
                playerLineIds.Add(normalizedLineId);
            }
        }

        DialogueHighlightAuthoring authoring = prefab.GetComponent<DialogueHighlightAuthoring>();
        if (authoring == null)
        {
            issues.Add(definition.stepId + ": missing DialogueHighlightAuthoring");
            return;
        }

        RectTransform rootRect = prefab.transform as RectTransform;
        float rootArea = rootRect == null ? 0f : Mathf.Abs(rootRect.rect.width * rootRect.rect.height);
        DialogueHighlightRegion[] regions = prefab.GetComponentsInChildren<DialogueHighlightRegion>(true);
        Dictionary<string, DialogueHighlightRegion> regionsById = new Dictionary<string, DialogueHighlightRegion>(StringComparer.Ordinal);
        for (int i = 0; i < regions.Length; i++)
        {
            DialogueHighlightRegion region = regions[i];
            if (region == null || string.IsNullOrWhiteSpace(region.RegionId))
            {
                issues.Add(definition.stepId + ": contains a highlight region without a region ID");
                continue;
            }
            if (!regionsById.TryAdd(region.RegionId, region))
            {
                issues.Add(definition.stepId + ": duplicate highlight region ID " + region.RegionId);
            }

            RectTransform rect = region.RectTransform;
            if (rect == null || rect.rect.width <= 0.5f || rect.rect.height <= 0.5f)
            {
                issues.Add(definition.stepId + ": highlight region has no visible area " + region.RegionId);
                continue;
            }

            float area = Mathf.Abs(rect.rect.width * rect.rect.height);
            if (rootArea > 0f && area / rootArea > 0.92f)
            {
                issues.Add(definition.stepId + ": highlight region is effectively full-screen " + region.RegionId);
            }
        }

        Dictionary<string, HashSet<string>> boundRegionIdsByLine = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        for (int bindingIndex = 0; bindingIndex < authoring.Bindings.Count; bindingIndex++)
        {
            DialogueHighlightBinding binding = authoring.Bindings[bindingIndex];
            if (binding == null)
            {
                issues.Add(definition.stepId + ": contains a null dialogue-highlight binding");
                continue;
            }

            string normalizedLineId = NormalizeCpsHighlightLineId(binding.LineId);
            if (!currentLineIds.Contains(normalizedLineId))
            {
                issues.Add(definition.stepId + ": binding references stale line ID " + binding.LineId);
            }
            if (playerLineIds.Contains(normalizedLineId))
            {
                issues.Add(definition.stepId + ": player dialogue must not highlight content (" + binding.LineId + ")");
            }

            if (!boundRegionIdsByLine.TryGetValue(normalizedLineId, out HashSet<string> boundRegionIds))
            {
                boundRegionIds = new HashSet<string>(StringComparer.Ordinal);
                boundRegionIdsByLine.Add(normalizedLineId, boundRegionIds);
            }
            for (int regionIndex = 0; regionIndex < binding.Regions.Count; regionIndex++)
            {
                DialogueHighlightRegion region = binding.Regions[regionIndex];
                if (region == null)
                {
                    issues.Add(definition.stepId + ": binding " + binding.LineId + " contains a missing region reference");
                    continue;
                }
                boundRegionIds.Add(region.RegionId);
            }
        }

        CpsHighlightPageSpec pageSpec = BuildCpsHighlightPageSpecs()
            .FirstOrDefault(spec => string.Equals(spec.stepId, definition.stepId, StringComparison.Ordinal));
        if (pageSpec == null)
        {
            issues.Add(definition.stepId + ": missing expected highlight specification");
            return;
        }

        for (int regionIndex = 0; regionIndex < pageSpec.regions.Length; regionIndex++)
        {
            if (!regionsById.ContainsKey(pageSpec.regions[regionIndex].id))
            {
                issues.Add(definition.stepId + ": missing expected highlight region " + pageSpec.regions[regionIndex].id);
            }
        }

        for (int bindingIndex = 0; bindingIndex < pageSpec.bindings.Length; bindingIndex++)
        {
            CpsHighlightBindingSpec expectedBinding = pageSpec.bindings[bindingIndex];
            string normalizedLineId = NormalizeCpsHighlightLineId(expectedBinding.lineId);
            DialogueHighlightYarnLine expectedLine = lines.FirstOrDefault(
                line => string.Equals(NormalizeCpsHighlightLineId(line.LineId), normalizedLineId, StringComparison.Ordinal));
            if (expectedLine == null)
            {
                issues.Add(definition.stepId + ": expected binding references missing line " + normalizedLineId);
                continue;
            }
            if (!string.Equals(expectedLine.Speaker, "Jim", StringComparison.OrdinalIgnoreCase))
            {
                issues.Add(definition.stepId + ": expected binding is not Jim dialogue " + normalizedLineId);
                continue;
            }
            if (!boundRegionIdsByLine.TryGetValue(normalizedLineId, out HashSet<string> actualRegionIds))
            {
                issues.Add(definition.stepId + ": dialogue line has no highlight binding " + normalizedLineId);
                continue;
            }

            for (int regionIndex = 0; regionIndex < expectedBinding.regionIds.Length; regionIndex++)
            {
                string expectedRegionId = expectedBinding.regionIds[regionIndex];
                if (!actualRegionIds.Contains(expectedRegionId))
                {
                    issues.Add(definition.stepId + ": dialogue line " + normalizedLineId + " is not bound to " + expectedRegionId);
                }
            }
        }
    }

    private sealed class CpsHighlightRegionSpec
    {
        public string id;
        public string label;
        public string[] selectors;
        public bool useNormalizedRect;
        public Vector2 normalizedMin;
        public Vector2 normalizedMax;
        public float padding = 9f;
    }

    private sealed class CpsHighlightBindingSpec
    {
        public string lineId;
        public string[] regionIds;
    }

    private sealed class CpsHighlightPageSpec
    {
        public string stepId;
        public CpsHighlightRegionSpec[] regions;
        public CpsHighlightBindingSpec[] bindings;
    }

    private static string NormalizeCpsHighlightLineId(string lineId)
    {
        if (string.IsNullOrWhiteSpace(lineId))
        {
            return string.Empty;
        }
        string trimmed = lineId.Trim();
        return trimmed.StartsWith("line:", StringComparison.Ordinal)
            ? trimmed
            : "line:" + trimmed;
    }

    private static CpsHighlightRegionSpec CpsR(string id, string label, params string[] selectors)
    {
        return new CpsHighlightRegionSpec
        {
            id = id,
            label = label,
            selectors = selectors,
            normalizedMin = Vector2.zero,
            normalizedMax = Vector2.one
        };
    }

    private static CpsHighlightRegionSpec CpsRS(
        string id,
        string label,
        string selector,
        Vector2 normalizedMin,
        Vector2 normalizedMax,
        float padding = 5f)
    {
        return new CpsHighlightRegionSpec
        {
            id = id,
            label = label,
            selectors = new[] { selector },
            useNormalizedRect = true,
            normalizedMin = normalizedMin,
            normalizedMax = normalizedMax,
            padding = padding
        };
    }

    private static CpsHighlightBindingSpec CpsB(string lineId, params string[] regionIds)
    {
        return new CpsHighlightBindingSpec
        {
            lineId = NormalizeCpsHighlightLineId(lineId),
            regionIds = regionIds
        };
    }

    private static CpsHighlightPageSpec CpsP(
        string stepId,
        CpsHighlightRegionSpec[] regions,
        CpsHighlightBindingSpec[] bindings)
    {
        return new CpsHighlightPageSpec
        {
            stepId = stepId,
            regions = regions ?? Array.Empty<CpsHighlightRegionSpec>(),
            bindings = bindings ?? Array.Empty<CpsHighlightBindingSpec>()
        };
    }
    private const string CpsHybridResetMapStepId = "cps_hybrid_hysteresis_summary";

    public static string ValidateCpsHybridResetMapAnimation()
    {
        List<string> issues = new List<string>();
        CpsScreenDefinition definition = FindCpsHybridResetMapDefinition();
        if (definition == null)
        {
            issues.Add("missing CPS hybrid reset-map screen definition");
        }
        else
        {
            string path = GetCpsPrefabPath(definition);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                issues.Add("missing prefab: " + path);
            }
            else
            {
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    ValidateCpsHybridResetMapAnimation(root, definition, issues);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        return issues.Count == 0
            ? "CPS hybrid reset-map animation validation passed."
            : "CPS hybrid reset-map animation validation found " + issues.Count
                + " issue(s):\n- " + string.Join("\n- ", issues);
    }

    private static void ValidateCpsHybridResetMapAnimation(
        GameObject root,
        CpsScreenDefinition definition,
        List<string> issues)
    {
        if (root == null
            || definition == null
            || !string.Equals(definition.stepId, CpsHybridResetMapStepId, StringComparison.Ordinal))
        {
            return;
        }

        Transform resetMap = FindCpsHybridDescendant(root.transform, "ResetMap");
        if (resetMap == null)
        {
            issues.Add(CpsHybridResetMapStepId + ": missing ResetMap");
            return;
        }

        CpsHybridResetMapAnimator[] animators = root.GetComponentsInChildren<CpsHybridResetMapAnimator>(true);
        if (animators.Length != 1)
        {
            issues.Add(CpsHybridResetMapStepId + ": expected exactly one reset-map animator, found " + animators.Length);
            return;
        }

        CpsHybridResetMapAnimator animator = animators[0];
        if (animator.transform != resetMap)
        {
            issues.Add(CpsHybridResetMapStepId + ": reset-map animator must be attached to ResetMap");
        }

        ValidateCpsHybridRect(animator.fallingBall, resetMap, "fallingBall", issues);
        ValidateCpsHybridRect(animator.risingBall, resetMap, "risingBall", issues);
        ValidateCpsHybridRect(animator.resetPulseTarget, resetMap, "resetPulseTarget", issues);
        ValidateCpsHybridGraphics(
            animator.fallingVisuals,
            resetMap,
            "fallingVisuals",
            issues,
            "BallBefore",
            "VelocityDown");
        ValidateCpsHybridGraphics(
            animator.guardVisuals,
            resetMap,
            "guardVisuals",
            issues,
            "Floor",
            "GuardRule");
        ValidateCpsHybridGraphics(
            animator.resetVisuals,
            resetMap,
            "resetVisuals",
            issues,
            "ResetArrow",
            "ResetArrow_Head",
            "ResetRule");
        ValidateCpsHybridGraphics(
            animator.risingVisuals,
            resetMap,
            "risingVisuals",
            issues,
            "BallAfter",
            "VelocityUp");
        ValidateCpsHybridGraphicGroupsDoNotOverlap(animator, issues);

        if (!(animator.fallEnd > 0f
            && animator.fallEnd < animator.impactEnd
            && animator.impactEnd < animator.riseEnd
            && animator.riseEnd < 1f))
        {
            issues.Add(CpsHybridResetMapStepId + ": animation timing must satisfy 0 < fallEnd < impactEnd < riseEnd < 1");
        }
        if (animator.cycleSeconds <= 0f)
        {
            issues.Add(CpsHybridResetMapStepId + ": cycleSeconds must be positive");
        }
        if (!(animator.impactOffset < animator.fallStartOffset))
        {
            issues.Add(CpsHybridResetMapStepId
                + ": ideal bounce motion must satisfy impactOffset < fallStartOffset");
        }

        float fallTravel = animator.fallStartOffset - animator.impactOffset;
        if (fallTravel <= 0f)
        {
            issues.Add(CpsHybridResetMapStepId
                + ": ideal bounce travel must be positive");
        }

        float fallDuration = animator.fallEnd;
        float riseDuration = animator.riseEnd - animator.impactEnd;
        if (!Mathf.Approximately(fallDuration, riseDuration))
        {
            issues.Add(CpsHybridResetMapStepId
                + ": ideal e = 1 fall and rise phases must have equal duration");
        }
        if (animator.resetPulseScale <= 0f)
        {
            issues.Add(CpsHybridResetMapStepId + ": resetPulseScale must visibly mark the instantaneous reset");
        }

        ValidateCpsHybridRuleLabel(
            resetMap,
            "GuardRule",
            "guard label",
            issues,
            "GUARD:",
            "h = 0",
            "v_before < 0");
        ValidateCpsHybridRuleLabel(
            resetMap,
            "ResetRule",
            "reset label",
            issues,
            "RESET:",
            "v_after",
            "-v_before",
            "e = 1");

        ValidateCpsHybridAnimationSamples(animator, issues);
    }

    private static void ValidateCpsHybridRuleLabel(
        Transform resetMap,
        string objectName,
        string labelName,
        List<string> issues,
        params string[] requiredFragments)
    {
        Transform rule = FindCpsHybridDescendant(resetMap, objectName);
        TMP_Text text = rule != null ? rule.GetComponentInChildren<TMP_Text>(true) : null;
        if (text == null)
        {
            issues.Add(CpsHybridResetMapStepId + ": missing " + labelName);
            return;
        }

        string value = text.text ?? string.Empty;
        for (int i = 0; i < requiredFragments.Length; i++)
        {
            if (!value.Contains(requiredFragments[i]))
            {
                issues.Add(CpsHybridResetMapStepId + ": " + labelName
                    + " is missing " + requiredFragments[i]);
            }
        }

        Vector2 textSize = GetReferenceSize(text.rectTransform);
        Vector2 preferred = text.GetPreferredValues(value);
        if (preferred.x > textSize.x + 2f || preferred.y > textSize.y + 2f)
        {
            issues.Add(CpsHybridResetMapStepId + ": " + labelName + " is clipped");
        }
        if (text.overflowMode == TextOverflowModes.Ellipsis)
        {
            issues.Add(CpsHybridResetMapStepId + ": " + labelName + " must not use ellipsis overflow");
        }
    }

    private static void ValidateCpsHybridAnimationSamples(
        CpsHybridResetMapAnimator animator,
        List<string> issues)
    {
        if (animator == null
            || animator.fallingBall == null
            || animator.risingBall == null
            || animator.resetPulseTarget == null)
        {
            return;
        }

        Vector2 fallingBase = animator.fallingBall.anchoredPosition;
        Vector2 risingBase = animator.risingBall.anchoredPosition;
        Vector3 fallingScale = animator.fallingBall.localScale;
        Vector3 risingScale = animator.risingBall.localScale;
        Vector3 resetScale = animator.resetPulseTarget.localScale;
        try
        {
            animator.SampleNormalizedTime(0f);
            float fallingStartY = animator.fallingBall.anchoredPosition.y;
            float risingImpactY = animator.risingBall.anchoredPosition.y;

            float guardSample = Mathf.Lerp(animator.fallEnd, animator.impactEnd, 0.14f);
            animator.SampleNormalizedTime(guardSample);
            bool guardPulsed = (animator.fallingBall.localScale - fallingScale).sqrMagnitude > 0.000001f;

            float resetSample = Mathf.Lerp(animator.fallEnd, animator.impactEnd, 0.64f);
            animator.SampleNormalizedTime(resetSample);
            bool resetPulsed = (animator.resetPulseTarget.localScale - resetScale).sqrMagnitude > 0.000001f;

            animator.SampleNormalizedTime(Mathf.Lerp(animator.impactEnd, animator.riseEnd, 0.5f));
            float risingMidY = animator.risingBall.anchoredPosition.y;

            animator.SampleNormalizedTime(animator.riseEnd);
            float risingPeakY = animator.risingBall.anchoredPosition.y;

            if (!(fallingStartY > fallingBase.y && risingImpactY < risingBase.y))
            {
                issues.Add(CpsHybridResetMapStepId + ": sampled fall does not move both state depictions toward impact");
            }
            if (!guardPulsed)
            {
                issues.Add(CpsHybridResetMapStepId + ": sampled impact phase does not visibly mark the guard");
            }
            if (!resetPulsed)
            {
                issues.Add(CpsHybridResetMapStepId + ": sampled reset phase does not pulse the reset rule");
            }
            if (risingMidY <= risingImpactY)
            {
                issues.Add(CpsHybridResetMapStepId + ": sampled post-reset state does not rebound upward");
            }

            float fallHeight = fallingStartY - fallingBase.y;
            float riseHeight = risingPeakY - risingBase.y;
            if (Mathf.Abs(fallHeight - riseHeight) > 0.01f)
            {
                issues.Add(CpsHybridResetMapStepId
                    + ": ideal e = 1 rebound peak must match the pre-impact start height");
            }

            float[] mirroredPhases = { 0.25f, 0.5f, 0.75f };
            for (int i = 0; i < mirroredPhases.Length; i++)
            {
                float phase = mirroredPhases[i];
                animator.SampleNormalizedTime(animator.fallEnd * (1f - phase));
                float fallingOffset = animator.fallingBall.anchoredPosition.y - fallingBase.y;
                animator.SampleNormalizedTime(
                    animator.impactEnd + (animator.riseEnd - animator.impactEnd) * phase);
                float risingOffset = animator.risingBall.anchoredPosition.y - risingBase.y;
                if (Mathf.Abs(fallingOffset - risingOffset) > 0.01f)
                {
                    issues.Add(CpsHybridResetMapStepId
                        + ": ideal e = 1 fall and rise trajectories are not mirrored at phase " + phase);
                    break;
                }
            }
        }
        finally
        {
            animator.RestoreVisualState();
        }

        if ((animator.fallingBall.anchoredPosition - fallingBase).sqrMagnitude > 0.000001f
            || (animator.risingBall.anchoredPosition - risingBase).sqrMagnitude > 0.000001f
            || (animator.fallingBall.localScale - fallingScale).sqrMagnitude > 0.000001f
            || (animator.risingBall.localScale - risingScale).sqrMagnitude > 0.000001f
            || (animator.resetPulseTarget.localScale - resetScale).sqrMagnitude > 0.000001f)
        {
            issues.Add(CpsHybridResetMapStepId + ": animation preview does not restore the editable base layout");
        }
    }

    private static CpsScreenDefinition FindCpsHybridResetMapDefinition()
    {
        for (int i = 0; i < CpsScreens.Length; i++)
        {
            CpsScreenDefinition definition = CpsScreens[i];
            if (definition != null
                && string.Equals(definition.stepId, CpsHybridResetMapStepId, StringComparison.Ordinal))
            {
                return definition;
            }
        }
        return null;
    }

    private static Transform FindCpsHybridDescendant(Transform root, string objectName)
    {
        if (root == null || string.IsNullOrWhiteSpace(objectName))
        {
            return null;
        }

        RectTransform[] descendants = root.GetComponentsInChildren<RectTransform>(true);
        for (int i = 0; i < descendants.Length; i++)
        {
            if (string.Equals(descendants[i].name, objectName, StringComparison.Ordinal))
            {
                return descendants[i];
            }
        }
        return null;
    }

    private static Graphic[] CollectCpsHybridGraphics(Transform root, params string[] objectNames)
    {
        List<Graphic> graphics = new List<Graphic>();
        HashSet<Graphic> seen = new HashSet<Graphic>();
        for (int nameIndex = 0; nameIndex < objectNames.Length; nameIndex++)
        {
            Transform target = FindCpsHybridDescendant(root, objectNames[nameIndex]);
            if (target == null)
            {
                continue;
            }

            Graphic[] found = target.GetComponentsInChildren<Graphic>(true);
            for (int graphicIndex = 0; graphicIndex < found.Length; graphicIndex++)
            {
                Graphic graphic = found[graphicIndex];
                if (graphic != null && seen.Add(graphic))
                {
                    graphics.Add(graphic);
                }
            }
        }
        return graphics.ToArray();
    }

    private static bool AreCpsHybridGraphicsUsable(Graphic[] graphics, Transform resetMap)
    {
        if (graphics == null || graphics.Length == 0)
        {
            return false;
        }

        HashSet<Graphic> seen = new HashSet<Graphic>();
        for (int i = 0; i < graphics.Length; i++)
        {
            Graphic graphic = graphics[i];
            if (graphic == null
                || !IsCpsHybridDescendant(graphic.transform, resetMap)
                || !seen.Add(graphic))
            {
                return false;
            }
        }
        return true;
    }

    private static bool IsCpsHybridDescendant(Transform candidate, Transform root)
    {
        return candidate != null
            && root != null
            && (candidate == root || candidate.IsChildOf(root));
    }

    private static void ValidateCpsHybridRect(
        RectTransform target,
        Transform resetMap,
        string fieldName,
        List<string> issues)
    {
        if (target == null || !IsCpsHybridDescendant(target.transform, resetMap))
        {
            issues.Add(CpsHybridResetMapStepId + ": " + fieldName + " is missing or outside ResetMap");
        }
    }

    private static void ValidateCpsHybridGraphics(
        Graphic[] graphics,
        Transform resetMap,
        string fieldName,
        List<string> issues,
        params string[] expectedObjectNames)
    {
        if (!AreCpsHybridGraphicsUsable(graphics, resetMap))
        {
            issues.Add(CpsHybridResetMapStepId + ": " + fieldName + " contains missing, duplicate, or external graphics");
            return;
        }

        HashSet<Graphic> actual = new HashSet<Graphic>(graphics);
        Graphic[] expected = CollectCpsHybridGraphics(resetMap, expectedObjectNames);
        for (int i = 0; i < expected.Length; i++)
        {
            if (!actual.Contains(expected[i]))
            {
                issues.Add(CpsHybridResetMapStepId + ": " + fieldName
                    + " does not include " + expected[i].transform.name);
            }
        }
    }

    private static void ValidateCpsHybridGraphicGroupsDoNotOverlap(
        CpsHybridResetMapAnimator animator,
        List<string> issues)
    {
        Dictionary<Graphic, string> owners = new Dictionary<Graphic, string>();
        RegisterCpsHybridGraphicGroup(animator.fallingVisuals, "fallingVisuals", owners, issues);
        RegisterCpsHybridGraphicGroup(animator.guardVisuals, "guardVisuals", owners, issues);
        RegisterCpsHybridGraphicGroup(animator.resetVisuals, "resetVisuals", owners, issues);
        RegisterCpsHybridGraphicGroup(animator.risingVisuals, "risingVisuals", owners, issues);
    }

    private static void RegisterCpsHybridGraphicGroup(
        Graphic[] graphics,
        string groupName,
        Dictionary<Graphic, string> owners,
        List<string> issues)
    {
        if (graphics == null)
        {
            return;
        }

        for (int i = 0; i < graphics.Length; i++)
        {
            Graphic graphic = graphics[i];
            if (graphic == null)
            {
                continue;
            }
            if (owners.TryGetValue(graphic, out string existingGroup))
            {
                issues.Add(CpsHybridResetMapStepId + ": " + graphic.transform.name
                    + " is shared by " + existingGroup + " and " + groupName);
            }
            else
            {
                owners.Add(graphic, groupName);
            }
        }
    }
}
