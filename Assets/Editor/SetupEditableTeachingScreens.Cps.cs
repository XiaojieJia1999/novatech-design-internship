#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static partial class SetupEditableTeachingScreens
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
    private static readonly Color CpsYellow = new Color(0.96f, 0.76f, 0.18f, 1f);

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

    [MenuItem("Tools/Training/Create CPS Teaching Screens")]
    public static void ExecuteCps()
    {
        ExecuteCpsInternal(false);
    }

    [MenuItem("Tools/Training/Rebuild CPS Teaching Screens (Overwrite)")]
    public static void ExecuteCpsOverwrite()
    {
        ExecuteCpsInternal(true);
    }

    [MenuItem("Tools/Training/Rebuild CPS Moore and Mealy Screens (Overwrite)")]
    public static void ExecuteCpsFsmMooreMealyOverwrite()
    {
        const string sceneFolder = "Assets/Resources/Training/TeachingScreens/level4/cps/scenes/";
        ImportAssetOptions importOptions = ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate;
        AssetDatabase.ImportAsset(sceneFolder + "cps_fsm_moore_scene.png", importOptions);
        AssetDatabase.ImportAsset(sceneFolder + "cps_fsm_mealy_output_scene.png", importOptions);
        bool rebuiltMoore = RebuildCpsTeachingScreen("cps_fsm_moore", false);
        bool rebuiltMealy = RebuildCpsTeachingScreen("cps_fsm_mealy", false);
        InstallCpsFsmMooreMealyDialogueHighlights();
        Debug.Log($"SetupEditableTeachingScreens: Moore rebuilt={rebuiltMoore}, Mealy rebuilt={rebuiltMealy}.");
    }

    public static bool RebuildCpsTeachingScreen(string stepId, bool refreshAssets = true)
    {
        if (string.IsNullOrWhiteSpace(stepId))
        {
            return false;
        }

        for (int i = 0; i < CpsScreens.Length; i++)
        {
            CpsScreenDefinition definition = CpsScreens[i];
            if (definition == null || !string.Equals(definition.stepId, stepId, StringComparison.Ordinal))
            {
                continue;
            }

            EnsureFolder("Assets/Resources/Training");
            EnsureFolder(RootPrefabFolder);
            EnsureFolder(Level4CpsFolder);
            EnsureFolder(GetCpsTeachingScreenFolder(definition));
            if (refreshAssets)
            {
                AssetDatabase.Refresh();
            }
            CreateCpsScreen(definition, true);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"SetupEditableTeachingScreens: rebuilt CPS teaching screen {stepId}.");
            return true;
        }

        Debug.LogWarning($"SetupEditableTeachingScreens: no CPS teaching screen definition found for {stepId}.");
        return false;
    }

    [MenuItem("Tools/Training/Validate CPS Teaching Screens")]
    public static void ValidateCpsTeachingScreensMenu()
    {
        Debug.Log(ValidateCpsTeachingScreens());
    }

    [MenuItem("Tools/Training/Upgrade CPS Flow Arrow Heads")]
    public static void UpgradeCpsFlowArrowHeadsMenu()
    {
        int converted = UpgradeCpsFlowArrowHeads();
        Debug.Log($"SetupEditableTeachingScreens: upgraded {converted} CPS flow arrow heads.");
    }

    public static int UpgradeCpsFlowArrowHeads()
    {
        int converted = 0;
        for (int i = 0; i < CpsScreens.Length; i++)
        {
            CpsScreenDefinition definition = CpsScreens[i];
            string path = GetCpsPrefabPath(definition);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                continue;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            bool changed = false;
            try
            {
                RectTransform[] rectTransforms = root.GetComponentsInChildren<RectTransform>(true);
                for (int transformIndex = 0; transformIndex < rectTransforms.Length; transformIndex++)
                {
                    RectTransform arrowRect = rectTransforms[transformIndex];
                    if (!TryGetCpsFlowLineForArrowHead(arrowRect, out RectTransform lineRect))
                    {
                        continue;
                    }

                    Image squareMarker = arrowRect.GetComponent<Image>();
                    if (squareMarker == null || arrowRect.GetComponent<TeachingArrowHeadGraphic>() != null)
                    {
                        continue;
                    }

                    Color color = squareMarker.color;
                    bool raycastTarget = squareMarker.raycastTarget;
                    Vector2 endpointOffset = arrowRect.anchoredPosition;
                    UnityEngine.Object.DestroyImmediate(squareMarker, true);

                    TeachingArrowHeadGraphic arrow = arrowRect.gameObject.AddComponent<TeachingArrowHeadGraphic>();
                    arrow.color = color;
                    arrow.raycastTarget = raycastTarget;
                    ConfigureCpsArrowHeadRect(
                        arrowRect,
                        lineRect.localEulerAngles.z,
                        Mathf.Abs(lineRect.sizeDelta.y),
                        endpointOffset);
                    changed = true;
                    converted++;
                }

                if (changed)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return converted;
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

    private static void ExecuteCpsInternal(bool overwriteExisting)
    {
        EnsureFolder("Assets/Resources/Training");
        EnsureFolder(RootPrefabFolder);
        EnsureFolder(Level4CpsFolder);
        EnsureFolder(CpsExplanationSceneFolder);
        AssetDatabase.Refresh();
        for (int i = 0; i < CpsExplanationStepIds.Length; i++)
        {
            string scenePath = GetCpsExplanationSceneAssetPath(CpsExplanationStepIds[i]);
            if (System.IO.File.Exists(scenePath))
            {
                AssetDatabase.ImportAsset(scenePath, ImportAssetOptions.ForceUpdate);
                ConfigureCpsExplanationTexture(scenePath);
            }
        }

        for (int i = 0; i < CpsScreens.Length; i++)
        {
            CreateCpsScreen(CpsScreens[i], overwriteExisting);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"SetupEditableTeachingScreens: {CpsScreens.Length} CPS teaching screen definitions processed.");
    }

    private static void CreateCpsScreen(CpsScreenDefinition definition, bool overwriteExisting)
    {
        string path = GetCpsPrefabPath(definition);
        if (!overwriteExisting && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.Log($"SetupEditableTeachingScreens: {path} already exists; keeping user-editable prefab.");
            return;
        }

        EnsureFolder(GetCpsTeachingScreenFolder(definition));
        GameObject root = CreatePageRoot(definition.stepId);
        CreatePanel(root.transform, "Background", Vector2.zero, Vector2.one, new Color(0.055f, 0.075f, 0.098f, 1f));

        TMP_Text title = CreateText(root.transform, "Title", definition.title, new Vector2(0.04f, 0.922f), new Vector2(0.96f, 0.982f), 44, TextAlignmentOptions.Left);
        ConfigureCpsText(title, 44f, 32f);
        TMP_Text subtitle = CreateText(root.transform, "Subtitle", definition.subtitle, new Vector2(0.04f, 0.868f), new Vector2(0.96f, 0.916f), 30, TextAlignmentOptions.Left);
        ConfigureCpsText(subtitle, 30f, 26f);

        RectTransform body = CreatePanel(root.transform, "TeachingBody", new Vector2(0.035f, 0.035f), new Vector2(0.965f, 0.858f), new Color(0.085f, 0.108f, 0.138f, 1f));
        float contentBottom = string.IsNullOrWhiteSpace(definition.footer) ? 0.035f : 0.17f;
        RectTransform content = CreatePanel(body, "Content", new Vector2(0.025f, contentBottom), new Vector2(0.975f, 0.975f), new Color(0.065f, 0.087f, 0.112f, 0.98f));
        BuildCpsContent(content, definition);

        if (!string.IsNullOrWhiteSpace(definition.footer))
        {
            RectTransform footer = CreatePanel(body, "KeyRule", new Vector2(0.025f, 0.025f), new Vector2(0.975f, 0.145f), new Color(0.11f, 0.15f, 0.19f, 1f));
            TMP_Text footerText = CreateText(footer, "Text", definition.footer, new Vector2(0.035f, 0.08f), new Vector2(0.965f, 0.92f), 28, TextAlignmentOptions.Center);
            ConfigureCpsText(footerText, 28f, 24f);
            footerText.color = new Color(0.88f, 0.96f, 1f, 1f);
        }

        SavePrefab(root, path);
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

    private static void ConfigureCpsText(TMP_Text text, float maxSize, float minSize)
    {
        if (text == null)
        {
            return;
        }

        text.enableAutoSizing = true;
        text.fontSize = maxSize;
        text.fontSizeMax = maxSize;
        text.fontSizeMin = minSize;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.margin = new Vector4(4f, 3f, 4f, 3f);
        text.raycastTarget = false;
    }

    private static void BuildCpsContent(RectTransform parent, CpsScreenDefinition definition)
    {
        if (TryGetCpsExplanationSceneAssetPath(definition.stepId, out string sceneAssetPath))
        {
            BuildCpsExplanationScene(parent, definition, sceneAssetPath);
            return;
        }

        switch (definition.layout)
        {
            case CpsLayout.Cards:
                BuildCpsCardGrid(parent, definition.cards);
                break;
            case CpsLayout.ComparisonTable:
                BuildCpsComparisonTable(parent, definition.table);
                break;
            case CpsLayout.ClosedLoop:
                BuildCpsClosedLoop(parent, definition.cards, false);
                break;
            case CpsLayout.Pyramid:
                BuildCpsPyramid(parent, definition.cards);
                break;
            case CpsLayout.ContinuousWave:
                BuildCpsContinuousWave(parent, definition.cards);
                break;
            case CpsLayout.DiscreteWave:
                BuildCpsDiscreteWave(parent, definition.cards);
                break;
            case CpsLayout.Sampling:
                BuildCpsSampling(parent);
                break;
            case CpsLayout.StateGraph:
                BuildCpsStateGraph(parent);
                break;
            case CpsLayout.HybridAutomaton:
                BuildCpsHybridAutomaton(parent, definition.cards);
                break;
            case CpsLayout.Hysteresis:
                BuildCpsHysteresis(parent);
                break;
            case CpsLayout.HybridSummary:
                BuildCpsHybridSummary(parent, definition.cards);
                break;
            case CpsLayout.VonNeumann:
                BuildCpsVonNeumann(parent);
                break;
            case CpsLayout.FetchCycle:
                BuildCpsFetchCycle(parent, definition.cards);
                break;
            case CpsLayout.BitField:
                BuildCpsBitField(parent, definition.stepId, definition.cards);
                break;
            case CpsLayout.Overflow:
                BuildCpsOverflow(parent);
                break;
            case CpsLayout.ParallelBus:
                BuildCpsParallelBus(parent);
                break;
            case CpsLayout.SerialBus:
                BuildCpsSerialBus(parent);
                break;
            case CpsLayout.TimerModes:
                BuildCpsTimerModes(parent);
                break;
            case CpsLayout.TimerCaptureCompare:
                BuildCpsTimerCaptureCompare(parent);
                break;
            case CpsLayout.Polling:
                BuildCpsPolling(parent);
                break;
            case CpsLayout.InterruptLifecycle:
                BuildCpsInterruptLifecycle(parent);
                break;
            case CpsLayout.SpiTopology:
                BuildCpsSpiTopology(parent);
                break;
            case CpsLayout.FaultMethods:
                BuildCpsFaultMethods(parent, definition.cards);
                break;
            case CpsLayout.TmrFailSafe:
                BuildCpsTmrFailSafe(parent, definition.cards);
                break;
            case CpsLayout.RequirementDimensions:
                BuildCpsRequirementDimensions(parent, definition.cards);
                break;
            case CpsLayout.EvidenceFlow:
                BuildCpsEvidenceFlow(parent, definition.cards);
                break;
            case CpsLayout.HilLoop:
                BuildCpsHilLoop(parent);
                break;
            case CpsLayout.FinalLoop:
                BuildCpsClosedLoop(parent, definition.cards, true);
                break;
            default:
                BuildCpsCardGrid(parent, definition.cards);
                break;
        }
    }

    private static void BuildCpsCardGrid(Transform parent, CpsCardDefinition[] cards)
    {
        if (cards == null || cards.Length == 0)
        {
            return;
        }

        int columns = cards.Length <= 3 ? cards.Length : cards.Length == 4 ? 2 : 3;
        int rows = Mathf.CeilToInt(cards.Length / (float)columns);
        const float outerGap = 0.025f;
        const float cellGap = 0.022f;
        float availableWidth = 1f - outerGap * 2f - cellGap * Mathf.Max(0, columns - 1);
        float cellWidth = availableWidth / columns;
        float availableHeight = 1f - outerGap * 2f - cellGap * Mathf.Max(0, rows - 1);
        float cellHeight = availableHeight / rows;

        for (int i = 0; i < cards.Length; i++)
        {
            int row = i / columns;
            int column = i % columns;
            int remainingInRow = Mathf.Min(columns, cards.Length - row * columns);
            float rowOffset = (columns - remainingInRow) * (cellWidth + cellGap) * 0.5f;
            float left = outerGap + rowOffset + column * (cellWidth + cellGap);
            float top = 1f - outerGap - row * (cellHeight + cellGap);
            CreateCpsConceptCard(parent, $"Concept_{i}", cards[i], new Vector2(left, top - cellHeight), new Vector2(left + cellWidth, top), cards.Length >= 5);
        }
    }

    private static RectTransform CreateCpsConceptCard(
        Transform parent,
        string name,
        CpsCardDefinition card,
        Vector2 anchorMin,
        Vector2 anchorMax,
        bool compact)
    {
        Color baseColor = card != null ? card.accent : CpsCyan;
        RectTransform panel = CreatePanel(parent, name, anchorMin, anchorMax, new Color(baseColor.r * 0.48f, baseColor.g * 0.48f, baseColor.b * 0.48f, 1f));
        CreatePanel(panel, "Accent", new Vector2(0f, 0f), new Vector2(0.025f, 1f), baseColor);

        TMP_Text title = CreateText(panel, "Title", card?.title ?? string.Empty, new Vector2(0.065f, 0.57f), new Vector2(0.955f, 0.93f), compact ? 30 : 32, TextAlignmentOptions.Center);
        ConfigureCpsText(title, compact ? 30f : 32f, compact ? 25f : 27f);
        title.color = Color.white;

        TMP_Text detail = CreateText(panel, "Detail", card?.detail ?? string.Empty, new Vector2(0.065f, 0.08f), new Vector2(0.955f, 0.56f), compact ? 26 : 28, TextAlignmentOptions.Center);
        ConfigureCpsText(detail, compact ? 26f : 28f, compact ? 23f : 24f);
        detail.color = new Color(0.86f, 0.93f, 0.98f, 1f);
        return panel;
    }

    private static void BuildCpsComparisonTable(Transform parent, CpsTableDefinition table)
    {
        if (table == null || table.headers == null || table.headers.Length == 0 || table.rows == null)
        {
            return;
        }

        int columnCount = table.headers.Length;
        float[] weights = new float[columnCount];
        float totalWeight = 0f;
        for (int i = 0; i < columnCount; i++)
        {
            weights[i] = table.columnWeights != null && i < table.columnWeights.Length
                ? Mathf.Max(0.1f, table.columnWeights[i])
                : 1f;
            totalWeight += weights[i];
        }

        const float gap = 0.006f;
        const float headerHeight = 0.145f;
        float availableWidth = 1f - gap * (columnCount + 1);
        float x = gap;
        for (int column = 0; column < columnCount; column++)
        {
            float width = availableWidth * weights[column] / totalWeight;
            RectTransform cell = CreatePanel(parent, $"Header_{column}", new Vector2(x, 1f - headerHeight - gap), new Vector2(x + width, 1f - gap), ProductDesignMiniGameUi.HeaderRegionColor);
            TMP_Text text = CreateText(cell, "Text", table.headers[column], new Vector2(0.035f, 0.08f), new Vector2(0.965f, 0.92f), 30, TextAlignmentOptions.Center);
            ConfigureCpsText(text, 30f, 26f);
            x += width + gap;
        }

        int rowCount = Mathf.Max(1, table.rows.Length);
        float bodyTop = 1f - headerHeight - gap * 2f;
        float rowHeight = (bodyTop - gap * (rowCount + 1)) / rowCount;
        for (int row = 0; row < table.rows.Length; row++)
        {
            float top = bodyTop - row * (rowHeight + gap);
            float bottom = top - rowHeight;
            CpsTableRowDefinition rowDefinition = table.rows[row];
            Color baseColor = rowDefinition != null ? rowDefinition.accent : CpsCyan;
            x = gap;
            for (int column = 0; column < columnCount; column++)
            {
                float width = availableWidth * weights[column] / totalWeight;
                float alpha = column == 0 ? 0.90f : Mathf.Lerp(0.72f, 0.54f, column / Mathf.Max(1f, columnCount - 1f));
                RectTransform cell = CreatePanel(parent, $"Row_{row}_Cell_{column}", new Vector2(x, bottom), new Vector2(x + width, top), new Color(baseColor.r, baseColor.g, baseColor.b, alpha));
                string value = rowDefinition?.cells != null && column < rowDefinition.cells.Length ? rowDefinition.cells[column] : string.Empty;
                TMP_Text text = CreateText(cell, "Text", value, new Vector2(0.035f, 0.07f), new Vector2(0.965f, 0.93f), column == 0 ? 30 : 28, column == 0 ? TextAlignmentOptions.Center : TextAlignmentOptions.Left);
                ConfigureCpsText(text, column == 0 ? 30f : 28f, column == 0 ? 26f : 24f);
                x += width + gap;
            }
        }
    }

    private static void BuildCpsClosedLoop(Transform parent, CpsCardDefinition[] cards, bool includeTimer)
    {
        int loopCount = Mathf.Min(4, cards?.Length ?? 0);
        if (loopCount < 4)
        {
            BuildCpsCardGrid(parent, cards);
            return;
        }

        float cardBottom = includeTimer ? 0.52f : 0.36f;
        float cardTop = includeTimer ? 0.91f : 0.88f;
        float returnY = includeTimer ? 0.38f : 0.20f;
        float[] lefts = { 0.025f, 0.275f, 0.525f, 0.775f };
        for (int i = 0; i < 3; i++)
        {
            CreateCpsFlowLine(parent, $"Forward_{i}", new Vector2(lefts[i] + 0.20f, 0.63f), new Vector2(lefts[i + 1], 0.63f), i == 0 ? CpsCyan : CpsOrange, 8f);
        }

        CreateLine(parent, "FeedbackDown", new Vector2(0.875f, cardBottom), new Vector2(0.875f, returnY), CpsGreen, 7f);
        CreateLine(parent, "FeedbackAcross", new Vector2(0.875f, returnY), new Vector2(0.125f, returnY), CpsGreen, 7f);
        CreateCpsFlowLine(parent, "FeedbackUp", new Vector2(0.125f, returnY), new Vector2(0.125f, cardBottom), CpsGreen, 7f);
        Vector2 feedbackMin = includeTimer ? new Vector2(0.025f, 0.285f) : new Vector2(0.31f, 0.12f);
        Vector2 feedbackMax = includeTimer ? new Vector2(0.37f, 0.39f) : new Vector2(0.69f, 0.25f);
        TMP_Text feedback = CreateText(parent, "FeedbackLabel", "physical feedback closes the loop", feedbackMin, feedbackMax, 27, TextAlignmentOptions.Center);
        ConfigureCpsText(feedback, 27f, 24f);
        feedback.color = new Color(0.58f, 1f, 0.76f, 1f);

        for (int i = 0; i < loopCount; i++)
        {
            CreateCpsConceptCard(parent, $"LoopNode_{i}", cards[i], new Vector2(lefts[i], cardBottom), new Vector2(lefts[i] + 0.20f, cardTop), true);
        }

        if (includeTimer && cards.Length > 4)
        {
            CreateCpsConceptCard(parent, "TimerNode", cards[4], new Vector2(0.36f, 0.035f), new Vector2(0.64f, 0.29f), true);
            CreateCpsFlowLine(parent, "TimerToSensor", new Vector2(0.45f, 0.29f), new Vector2(0.38f, cardBottom), CpsBlue, 6f);
            CreateCpsFlowLine(parent, "TimerToController", new Vector2(0.55f, 0.29f), new Vector2(0.625f, cardBottom), CpsBlue, 6f);
        }
    }

    private static void BuildCpsPyramid(Transform parent, CpsCardDefinition[] cards)
    {
        if (cards == null || cards.Length < 5)
        {
            BuildCpsCardGrid(parent, cards);
            return;
        }

        const float levelHeight = 0.165f;
        for (int level = 0; level < 5; level++)
        {
            CpsCardDefinition card = cards[level];
            float width = 0.90f - level * 0.12f;
            float bottom = 0.075f + level * levelHeight;
            RectTransform tier = CreatePanel(parent, $"Level_{level + 1}", new Vector2(0.5f - width * 0.5f, bottom), new Vector2(0.5f + width * 0.5f, bottom + levelHeight - 0.012f), card.accent);
            TMP_Text title = CreateText(tier, "Title", card.title, new Vector2(0.03f, 0.50f), new Vector2(0.97f, 0.94f), 29, TextAlignmentOptions.Center);
            ConfigureCpsText(title, 29f, 25f);
            TMP_Text detail = CreateText(tier, "Detail", card.detail, new Vector2(0.03f, 0.08f), new Vector2(0.97f, 0.49f), 25, TextAlignmentOptions.Center);
            ConfigureCpsText(detail, 25f, 22f);
        }

        TMP_Text direction = CreateText(parent, "Direction", "capability and autonomy grow upward", new Vector2(0.01f, 0.22f), new Vector2(0.16f, 0.80f), 26, TextAlignmentOptions.Center);
        ConfigureCpsText(direction, 26f, 23f);
        direction.color = new Color(0.82f, 0.92f, 1f, 1f);
    }

    private static void BuildCpsContinuousWave(Transform parent, CpsCardDefinition[] cards)
    {
        RectTransform chart = CreateCpsChart(parent, "ContinuousChart", new Vector2(0.035f, 0.34f), new Vector2(0.965f, 0.96f), "value", "continuous time");
        Vector2[] points = new Vector2[41];
        for (int i = 0; i < points.Length; i++)
        {
            float x = 0.10f + i / 40f * 0.82f;
            float y = 0.51f + Mathf.Sin(i / 40f * Mathf.PI * 2.2f) * 0.27f;
            points[i] = new Vector2(x, y);
        }

        DrawCpsPolyline(chart, "AnalogCurve", points, CpsGreen, 7f);
        TMP_Text label = CreateText(chart, "CurveLabel", "smooth physical signal", new Vector2(0.56f, 0.70f), new Vector2(0.91f, 0.88f), 28, TextAlignmentOptions.Center);
        ConfigureCpsText(label, 28f, 24f);
        label.color = new Color(0.62f, 1f, 0.78f, 1f);
        BuildCpsCardStrip(parent, cards, 0.035f, 0.29f);
    }

    private static void BuildCpsDiscreteWave(Transform parent, CpsCardDefinition[] cards)
    {
        RectTransform chart = CreateCpsChart(parent, "DiscreteChart", new Vector2(0.035f, 0.34f), new Vector2(0.965f, 0.96f), "stored code", "clock ticks");
        const int samples = 12;
        Vector2 previous = Vector2.zero;
        for (int i = 0; i < samples; i++)
        {
            float x = 0.11f + i / (float)(samples - 1) * 0.80f;
            float analog = 0.50f + Mathf.Sin(i / (float)(samples - 1) * Mathf.PI * 2.2f) * 0.27f;
            float y = Mathf.Round(analog * 8f) / 8f;
            CreateLine(chart, $"Stem_{i}", new Vector2(x, 0.12f), new Vector2(x, y), new Color(CpsCyan.r, CpsCyan.g, CpsCyan.b, 0.55f), 3f);
            CreateMarker(chart, $"Sample_{i}", new Vector2(x, y), 16f, CpsCyan);
            if (i > 0)
            {
                CreateLine(chart, $"StepHorizontal_{i}", previous, new Vector2(x, previous.y), CpsPurple, 6f);
                CreateLine(chart, $"StepVertical_{i}", new Vector2(x, previous.y), new Vector2(x, y), CpsPurple, 6f);
            }

            previous = new Vector2(x, y);
        }

        BuildCpsCardStrip(parent, cards, 0.035f, 0.29f);
    }

    private static void BuildCpsSampling(Transform parent)
    {
        RectTransform upper = CreatePanel(parent, "SamplingPipeline", new Vector2(0.025f, 0.49f), new Vector2(0.975f, 0.975f), new Color(0.075f, 0.10f, 0.13f, 1f));
        RectTransform analog = CreateCpsChart(upper, "AnalogSignal", new Vector2(0.02f, 0.12f), new Vector2(0.35f, 0.90f), string.Empty, "time");
        Vector2[] curve = new Vector2[25];
        for (int i = 0; i < curve.Length; i++)
        {
            curve[i] = new Vector2(0.10f + i / 24f * 0.80f, 0.50f + Mathf.Sin(i / 24f * Mathf.PI * 2f) * 0.27f);
        }
        DrawCpsPolyline(analog, "InputCurve", curve, CpsGreen, 5f);
        for (int i = 0; i < 7; i++)
        {
            float t = i / 6f;
            float x = 0.10f + t * 0.80f;
            float y = 0.50f + Mathf.Sin(t * Mathf.PI * 2f) * 0.27f;
            CreateMarker(analog, $"Sample_{i}", new Vector2(x, y), 13f, CpsYellow);
        }
        TMP_Text analogLabel = CreateText(analog, "Label", "regular samples", new Vector2(0.28f, 0.78f), new Vector2(0.88f, 0.95f), 25, TextAlignmentOptions.Center);
        ConfigureCpsText(analogLabel, 25f, 22f);

        CpsCardDefinition adcCard = Card("ADC", "sample time + quantize value", CpsPurple);
        CreateCpsConceptCard(upper, "Adc", adcCard, new Vector2(0.405f, 0.24f), new Vector2(0.595f, 0.78f), true);
        CreateCpsFlowLine(upper, "ToAdc", new Vector2(0.35f, 0.50f), new Vector2(0.405f, 0.50f), CpsCyan, 7f);
        CreateCpsFlowLine(upper, "FromAdc", new Vector2(0.595f, 0.50f), new Vector2(0.65f, 0.50f), CpsCyan, 7f);

        RectTransform codes = CreatePanel(upper, "DigitalCodes", new Vector2(0.65f, 0.12f), new Vector2(0.98f, 0.90f), new Color(0.10f, 0.13f, 0.17f, 1f));
        string[] codeValues = { "011", "101", "111", "101", "011", "001" };
        for (int i = 0; i < codeValues.Length; i++)
        {
            float y = 0.83f - i * 0.13f;
            RectTransform code = CreatePanel(codes, $"Code_{i}", new Vector2(0.16f, y - 0.09f), new Vector2(0.84f, y), i % 2 == 0 ? CpsCyan : CpsPurple);
            TMP_Text text = CreateText(code, "Text", codeValues[i], Vector2.zero, Vector2.one, 27, TextAlignmentOptions.Center);
            ConfigureCpsText(text, 27f, 24f);
        }
        TMP_Text codeLabel = CreateText(codes, "Label", "quantized codes", new Vector2(0.10f, 0.84f), new Vector2(0.90f, 0.98f), 25, TextAlignmentOptions.Center);
        ConfigureCpsText(codeLabel, 25f, 22f);

        RectTransform alias = CreatePanel(parent, "AliasingComparison", new Vector2(0.025f, 0.025f), new Vector2(0.975f, 0.45f), new Color(0.075f, 0.10f, 0.13f, 1f));
        TMP_Text aliasTitle = CreateText(alias, "Title", "Too few samples can create a false slow pattern", new Vector2(0.04f, 0.78f), new Vector2(0.96f, 0.96f), 28, TextAlignmentOptions.Center);
        ConfigureCpsText(aliasTitle, 28f, 24f);
        Vector2[] fast = new Vector2[33];
        Vector2[] falseSlow = new Vector2[17];
        for (int i = 0; i < fast.Length; i++)
        {
            float x = 0.08f + i / 32f * 0.84f;
            fast[i] = new Vector2(x, 0.47f + Mathf.Sin(i / 32f * Mathf.PI * 8f) * 0.17f);
        }
        for (int i = 0; i < falseSlow.Length; i++)
        {
            float x = 0.08f + i / 16f * 0.84f;
            falseSlow[i] = new Vector2(x, 0.30f + Mathf.Sin(i / 16f * Mathf.PI * 2f) * 0.10f);
        }
        DrawCpsPolyline(alias, "ActualFastSignal", fast, new Color(CpsRed.r, CpsRed.g, CpsRed.b, 0.70f), 4f);
        DrawCpsPolyline(alias, "FalseSlowSignal", falseSlow, CpsYellow, 6f);
    }

    private static void BuildCpsStateGraph(Transform parent)
    {
        Vector2 red = new Vector2(0.15f, 0.68f);
        Vector2 redYellow = new Vector2(0.42f, 0.68f);
        Vector2 green = new Vector2(0.69f, 0.68f);
        Vector2 yellow = new Vector2(0.69f, 0.26f);
        CreateCpsFlowLine(parent, "RedToRedYellow", red + new Vector2(0.075f, 0f), redYellow - new Vector2(0.075f, 0f), CpsCyan, 6f);
        CreateCpsFlowLine(parent, "RedYellowToGreen", redYellow + new Vector2(0.075f, 0f), green - new Vector2(0.075f, 0f), CpsCyan, 6f);
        CreateCpsFlowLine(parent, "GreenToYellow", green + new Vector2(0f, -0.11f), yellow + new Vector2(0f, 0.11f), CpsOrange, 6f);
        CreateLine(parent, "YellowReturnDown", yellow - new Vector2(0.075f, 0f), new Vector2(0.15f, 0.26f), CpsOrange, 6f);
        CreateCpsFlowLine(parent, "YellowReturnUp", new Vector2(0.15f, 0.26f), red - new Vector2(0f, 0.11f), CpsOrange, 6f);

        CreateCpsStateNode(parent, "RedState", "RED\nstop", red, CpsRed);
        CreateCpsStateNode(parent, "RedYellowState", "RED + YELLOW\nprepare", redYellow, CpsOrange);
        CreateCpsStateNode(parent, "GreenState", "GREEN\ngo", green, CpsGreen);
        CreateCpsStateNode(parent, "YellowState", "YELLOW\nclear", yellow, CpsYellow);

        CreateCpsTransitionLabel(parent, "TimerInput_1", "timer / lamps", new Vector2(0.285f, 0.86f));
        CreateCpsTransitionLabel(parent, "TimerInput_2", "timer / lamps", new Vector2(0.555f, 0.86f));
        CreateCpsTransitionLabel(parent, "TimerInput_3", "timer / lamps", new Vector2(0.705f, 0.47f));
        CreateCpsTransitionLabel(parent, "TimerInput_4", "timer / lamps", new Vector2(0.40f, 0.18f));

        RectTransform legend = CreatePanel(parent, "Legend", new Vector2(0.80f, 0.18f), new Vector2(0.98f, 0.84f), new Color(0.11f, 0.14f, 0.18f, 1f));
        CreateCpsLegendEntry(legend, "State", "current mode", 0.78f, CpsPurple);
        CreateCpsLegendEntry(legend, "Input", "timer event", 0.57f, CpsCyan);
        CreateCpsLegendEntry(legend, "Transition", "labelled arrow", 0.36f, CpsOrange);
        CreateCpsLegendEntry(legend, "Output", "lamp command", 0.15f, CpsGreen);
    }

    private static void BuildCpsHybridAutomaton(Transform parent, CpsCardDefinition[] cards)
    {
        RectTransform wait = CreateCpsConceptCard(parent, "WaitMode", cards[1], new Vector2(0.06f, 0.48f), new Vector2(0.39f, 0.91f), false);
        RectTransform cool = CreateCpsConceptCard(parent, "CoolMode", cards[0], new Vector2(0.61f, 0.48f), new Vector2(0.94f, 0.91f), false);
        CreateCpsFlowLine(parent, "WaitToCool", new Vector2(0.39f, 0.72f), new Vector2(0.61f, 0.72f), CpsRed, 7f);
        CreateCpsFlowLine(parent, "CoolToWait", new Vector2(0.61f, 0.57f), new Vector2(0.39f, 0.57f), CpsCyan, 7f);
        CreateCpsTransitionLabel(parent, "HotGuard", "T > 25 °C", new Vector2(0.50f, 0.78f));
        CreateCpsTransitionLabel(parent, "CoolGuard", "T < 20 °C", new Vector2(0.50f, 0.50f));

        RectTransform plot = CreateCpsChart(parent, "TemperatureDynamics", new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.40f), "T", "time");
        DrawCpsPolyline(plot, "WaitRise", new[] { new Vector2(0.12f, 0.32f), new Vector2(0.47f, 0.76f) }, CpsOrange, 7f);
        DrawCpsPolyline(plot, "CoolFall", new[] { new Vector2(0.47f, 0.76f), new Vector2(0.86f, 0.27f) }, CpsCyan, 7f);
        // These labels sit inside a short chart. Give them enough normalized height
        // for TMP's minimum font size instead of inheriting the root-screen pill size.
        CreateCpsTransitionLabel(plot, "WaitLabel", "Wait: T rises", new Vector2(0.28f, 0.70f), new Vector2(0.12f, 0.10f));
        CreateCpsTransitionLabel(plot, "CoolLabel", "Cool: T falls", new Vector2(0.68f, 0.36f), new Vector2(0.12f, 0.10f));
    }

    private static void BuildCpsHysteresis(Transform parent)
    {
        RectTransform single = CreateCpsChart(parent, "SingleThreshold", new Vector2(0.025f, 0.08f), new Vector2(0.485f, 0.94f), "temperature", "time");
        RectTransform dual = CreateCpsChart(parent, "HysteresisBand", new Vector2(0.515f, 0.08f), new Vector2(0.975f, 0.94f), "temperature", "time");
        TMP_Text singleTitle = CreateText(single, "Title", "ONE THRESHOLD: chatter", new Vector2(0.08f, 0.84f), new Vector2(0.92f, 0.96f), 28, TextAlignmentOptions.Center);
        ConfigureCpsText(singleTitle, 28f, 24f);
        singleTitle.color = new Color(1f, 0.62f, 0.62f, 1f);
        TMP_Text dualTitle = CreateText(dual, "Title", "TWO THRESHOLDS: stable band", new Vector2(0.08f, 0.84f), new Vector2(0.92f, 0.96f), 28, TextAlignmentOptions.Center);
        ConfigureCpsText(dualTitle, 28f, 24f);
        dualTitle.color = new Color(0.62f, 1f, 0.78f, 1f);
        CreateLine(single, "Threshold", new Vector2(0.12f, 0.52f), new Vector2(0.90f, 0.52f), CpsYellow, 4f);
        Vector2[] chatter = new Vector2[17];
        for (int i = 0; i < chatter.Length; i++)
        {
            chatter[i] = new Vector2(0.12f + i / 16f * 0.78f, 0.52f + (i % 2 == 0 ? -0.06f : 0.06f));
        }
        DrawCpsPolyline(single, "NoisyTemperature", chatter, CpsRed, 6f);
        CreateBand(dual, "StableBand", new Vector2(0.12f, 0.35f), new Vector2(0.90f, 0.68f), new Color(CpsGreen.r, CpsGreen.g, CpsGreen.b, 0.18f));
        CreateLine(dual, "OnThreshold", new Vector2(0.12f, 0.68f), new Vector2(0.90f, 0.68f), CpsRed, 4f);
        CreateLine(dual, "OffThreshold", new Vector2(0.12f, 0.35f), new Vector2(0.90f, 0.35f), CpsCyan, 4f);
        CreateCpsTransitionLabel(dual, "OnLabel", "ON above 25 °C", new Vector2(0.52f, 0.73f));
        CreateCpsTransitionLabel(dual, "OffLabel", "OFF below 20 °C", new Vector2(0.52f, 0.29f));
        DrawCpsPolyline(dual, "TemperatureCycle", new[]
        {
            new Vector2(0.14f, 0.38f), new Vector2(0.34f, 0.66f), new Vector2(0.55f, 0.36f), new Vector2(0.76f, 0.66f), new Vector2(0.88f, 0.48f)
        }, CpsGreen, 6f);
    }

    private static void BuildCpsHybridSummary(Transform parent, CpsCardDefinition[] cards)
    {
        RectTransform concepts = CreatePanel(parent, "HybridParts", new Vector2(0.025f, 0.43f), new Vector2(0.975f, 0.975f), new Color(0.075f, 0.10f, 0.13f, 1f));
        BuildCpsCardStrip(concepts, cards, 0.05f, 0.95f);

        RectTransform reset = CreatePanel(parent, "ResetMap", new Vector2(0.025f, 0.025f), new Vector2(0.975f, 0.39f), new Color(0.075f, 0.10f, 0.13f, 1f));
        TMP_Text title = CreateText(reset, "Title", "RESET MAP EXAMPLE: bouncing ball", new Vector2(0.04f, 0.76f), new Vector2(0.96f, 0.96f), 28, TextAlignmentOptions.Center);
        ConfigureCpsText(title, 28f, 24f);
        CreateMarker(reset, "BallBefore", new Vector2(0.24f, 0.49f), 36f, CpsOrange);
        CreateLine(reset, "VelocityDown", new Vector2(0.24f, 0.65f), new Vector2(0.24f, 0.31f), CpsRed, 7f);
        CreateLine(reset, "Floor", new Vector2(0.10f, 0.20f), new Vector2(0.90f, 0.20f), new Color(0.82f, 0.88f, 0.94f, 1f), 6f);
        CreateCpsFlowLine(reset, "ResetArrow", new Vector2(0.34f, 0.48f), new Vector2(0.60f, 0.48f), CpsPurple, 7f);
        // Keep the enabling guard and the instantaneous value update visually distinct.
        CreateCpsTransitionLabel(
            reset,
            "GuardRule",
            CpsHybridGuardRule,
            new Vector2(0.485f, 0.645f),
            new Vector2(0.215f, 0.085f),
            20f,
            20f);
        CreateCpsTransitionLabel(
            reset,
            "ResetRule",
            CpsHybridResetRule,
            new Vector2(0.485f, 0.315f),
            new Vector2(0.215f, 0.085f),
            20f,
            20f);
        CreateMarker(reset, "BallAfter", new Vector2(0.74f, 0.49f), 36f, CpsGreen);
        CreateLine(reset, "VelocityUp", new Vector2(0.74f, 0.31f), new Vector2(0.74f, 0.65f), CpsGreen, 7f);
        ConfigureCpsHybridResetMapAnimation(reset);
    }

    private static void BuildCpsVonNeumann(Transform parent)
    {
        RectTransform memory = CreateCpsBlock(parent, "Memory", "MEMORY", "program + data", new Vector2(0.06f, 0.56f), new Vector2(0.29f, 0.88f), CpsBlue);
        RectTransform cpu = CreateCpsBlock(parent, "CPU", "CPU", "Control Unit + ALU", new Vector2(0.39f, 0.46f), new Vector2(0.61f, 0.92f), CpsPurple);
        RectTransform io = CreateCpsBlock(parent, "InputOutput", "INPUT / OUTPUT", "sensors + actuators", new Vector2(0.71f, 0.56f), new Vector2(0.94f, 0.88f), CpsGreen);

        RectTransform cu = CreatePanel(cpu, "ControlUnit", new Vector2(0.10f, 0.56f), new Vector2(0.90f, 0.86f), new Color(0.34f, 0.24f, 0.58f, 1f));
        TMP_Text cuText = CreateText(cu, "Text", "CONTROL UNIT", Vector2.zero, Vector2.one, 27, TextAlignmentOptions.Center);
        ConfigureCpsText(cuText, 27f, 24f);
        RectTransform alu = CreatePanel(cpu, "ALU", new Vector2(0.10f, 0.16f), new Vector2(0.90f, 0.46f), new Color(0.48f, 0.30f, 0.64f, 1f));
        TMP_Text aluText = CreateText(alu, "Text", "ALU", Vector2.zero, Vector2.one, 29, TextAlignmentOptions.Center);
        ConfigureCpsText(aluText, 29f, 25f);

        CreateLine(parent, "BusMain", new Vector2(0.12f, 0.32f), new Vector2(0.88f, 0.32f), CpsCyan, 12f);
        CreateLine(parent, "MemoryBus", new Vector2(0.175f, 0.56f), new Vector2(0.175f, 0.32f), CpsCyan, 8f);
        CreateLine(parent, "CpuBus", new Vector2(0.50f, 0.46f), new Vector2(0.50f, 0.32f), CpsCyan, 8f);
        CreateLine(parent, "IoBus", new Vector2(0.825f, 0.56f), new Vector2(0.825f, 0.32f), CpsCyan, 8f);
        TMP_Text bus = CreateText(parent, "BusLabel", "shared address + data + control buses", new Vector2(0.25f, 0.18f), new Vector2(0.75f, 0.29f), 28, TextAlignmentOptions.Center);
        ConfigureCpsText(bus, 28f, 24f);
        bus.color = new Color(0.62f, 0.93f, 1f, 1f);

        _ = memory;
        _ = io;
    }

    private static void BuildCpsFetchCycle(Transform parent, CpsCardDefinition[] cards)
    {
        RectTransform cycle = CreatePanel(parent, "InstructionCycle", new Vector2(0.025f, 0.36f), new Vector2(0.975f, 0.975f), new Color(0.075f, 0.10f, 0.13f, 1f));
        float[] lefts = { 0.02f, 0.27f, 0.52f, 0.77f };
        for (int i = 0; i < 3; i++)
        {
            CreateCpsFlowLine(cycle, $"CycleArrow_{i}", new Vector2(lefts[i] + 0.20f, 0.52f), new Vector2(lefts[i + 1], 0.52f), CpsCyan, 7f);
        }
        for (int i = 0; i < Mathf.Min(4, cards?.Length ?? 0); i++)
        {
            CreateCpsConceptCard(cycle, $"CycleStep_{i}", cards[i], new Vector2(lefts[i], 0.22f), new Vector2(lefts[i] + 0.20f, 0.82f), true);
        }

        RectTransform bottleneck = CreatePanel(parent, "Bottleneck", new Vector2(0.025f, 0.025f), new Vector2(0.975f, 0.32f), new Color(0.15f, 0.105f, 0.105f, 1f));
        RectTransform program = CreateCpsBlock(bottleneck, "Program", "PROGRAM", "instructions", new Vector2(0.04f, 0.20f), new Vector2(0.24f, 0.82f), CpsPurple);
        RectTransform data = CreateCpsBlock(bottleneck, "Data", "DATA", "operands", new Vector2(0.04f, 0.02f), new Vector2(0.24f, 0.38f), CpsBlue);
        RectTransform narrowBus = CreatePanel(bottleneck, "SharedPath", new Vector2(0.35f, 0.39f), new Vector2(0.62f, 0.58f), CpsRed);
        TMP_Text narrowText = CreateText(narrowBus, "Text", "ONE SHARED TRANSFER PATH", Vector2.zero, Vector2.one, 25, TextAlignmentOptions.Center);
        ConfigureCpsText(narrowText, 25f, 22f);
        CreateCpsFlowLine(bottleneck, "MemoryToBus", new Vector2(0.24f, 0.49f), new Vector2(0.35f, 0.49f), CpsRed, 7f);
        CreateCpsFlowLine(bottleneck, "BusToCpu", new Vector2(0.62f, 0.49f), new Vector2(0.72f, 0.49f), CpsRed, 7f);
        CreateCpsBlock(bottleneck, "Cpu", "CPU", "fetches instructions and data", new Vector2(0.72f, 0.18f), new Vector2(0.96f, 0.82f), CpsOrange);
        _ = program;
        _ = data;
    }

    private static void BuildCpsBitField(Transform parent, string stepId, CpsCardDefinition[] cards)
    {
        RectTransform field = CreatePanel(parent, "BitRepresentation", new Vector2(0.035f, 0.38f), new Vector2(0.965f, 0.95f), new Color(0.075f, 0.10f, 0.13f, 1f));
        if (stepId == "cps_numbers_floating_point")
        {
            CreateCpsBitGroup(field, "Sign", "SIGN\n1 bit", "0", new Vector2(0.04f, 0.24f), new Vector2(0.17f, 0.82f), CpsRed);
            CreateCpsBitGroup(field, "Exponent", "EXPONENT\n8 bits", "10000001", new Vector2(0.19f, 0.24f), new Vector2(0.48f, 0.82f), CpsPurple);
            CreateCpsBitGroup(field, "Fraction", "FRACTION\n23 bits", "1011000...", new Vector2(0.50f, 0.24f), new Vector2(0.96f, 0.82f), CpsCyan);
            TMP_Text formula = CreateText(field, "Formula", "value = sign x scale(exponent) x precision(fraction)", new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.20f), 27, TextAlignmentOptions.Center);
            ConfigureCpsText(formula, 27f, 24f);
        }
        else
        {
            string bits = stepId == "cps_numbers_unsigned" ? "11111111" : "01100100";
            string[] weights = stepId == "cps_numbers_unsigned"
                ? new[] { "128", "64", "32", "16", "8", "4", "2", "1" }
                : new[] { "-128", "64", "32", "16", "8", "4", "2", "1" };
            for (int i = 0; i < 8; i++)
            {
                float left = 0.045f + i * 0.116f;
                Color color = stepId == "cps_numbers_twos_complement" && i == 0 ? CpsRed : i % 2 == 0 ? CpsCyan : CpsBlue;
                RectTransform bit = CreatePanel(field, $"Bit_{7 - i}", new Vector2(left, 0.32f), new Vector2(left + 0.095f, 0.76f), color);
                TMP_Text value = CreateText(bit, "Value", bits[i].ToString(), new Vector2(0.08f, 0.34f), new Vector2(0.92f, 0.90f), 38, TextAlignmentOptions.Center);
                ConfigureCpsText(value, 38f, 30f);
                TMP_Text weight = CreateText(bit, "Weight", weights[i], new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.34f), 23, TextAlignmentOptions.Center);
                ConfigureCpsText(weight, 23f, 21f);
            }

            TMP_Text range = CreateText(field, "Range", stepId == "cps_numbers_unsigned" ? "8-bit unsigned range: 0 ... 255" : "8-bit two's-complement range: -128 ... 127", new Vector2(0.12f, 0.07f), new Vector2(0.88f, 0.25f), 29, TextAlignmentOptions.Center);
            ConfigureCpsText(range, 29f, 25f);
        }

        BuildCpsCardStrip(parent, cards, 0.035f, 0.32f);
    }

    private static void BuildCpsOverflow(Transform parent)
    {
        RectTransform unsignedPanel = CreatePanel(parent, "UnsignedWrap", new Vector2(0.025f, 0.48f), new Vector2(0.49f, 0.975f), new Color(0.08f, 0.13f, 0.17f, 1f));
        CreateCpsEquation(unsignedPanel, "UINT8", "255 + 1", "0b00000000  =  0", CpsCyan);
        RectTransform signedPanel = CreatePanel(parent, "SignedWrap", new Vector2(0.51f, 0.48f), new Vector2(0.975f, 0.975f), new Color(0.16f, 0.09f, 0.10f, 1f));
        CreateCpsEquation(signedPanel, "INT8", "100 + 80", "0b10110100  =  -76", CpsRed);

        RectTransform consequence = CreatePanel(parent, "PhysicalConsequence", new Vector2(0.025f, 0.245f), new Vector2(0.975f, 0.44f), new Color(0.18f, 0.095f, 0.095f, 1f));
        TMP_Text consequenceText = CreateText(consequence, "Text", "large positive command  ->  wrapped negative command  ->  actuator moves the wrong way", new Vector2(0.04f, 0.10f), new Vector2(0.96f, 0.90f), 29, TextAlignmentOptions.Center);
        ConfigureCpsText(consequenceText, 29f, 25f);
        consequenceText.color = new Color(1f, 0.78f, 0.72f, 1f);

        string[] protections = { "wider type", "scaling", "range analysis", "runtime check", "safe saturation" };
        for (int i = 0; i < protections.Length; i++)
        {
            float left = 0.025f + i * 0.19f;
            RectTransform guard = CreatePanel(parent, $"Guard_{i}", new Vector2(left, 0.025f), new Vector2(left + 0.175f, 0.20f), i % 2 == 0 ? CpsGreen : CpsPurple);
            TMP_Text text = CreateText(guard, "Text", protections[i], new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f), 25, TextAlignmentOptions.Center);
            ConfigureCpsText(text, 25f, 22f);
        }
    }

    private static void BuildCpsParallelBus(Transform parent)
    {
        CreateCpsBlock(parent, "Source", "CONTROLLER", "8-bit output port", new Vector2(0.035f, 0.31f), new Vector2(0.25f, 0.79f), CpsPurple);
        CreateCpsBlock(parent, "Target", "PERIPHERAL", "8-bit input port", new Vector2(0.75f, 0.31f), new Vector2(0.965f, 0.79f), CpsGreen);
        for (int bit = 0; bit < 8; bit++)
        {
            float y = 0.34f + bit * 0.062f;
            CreateLine(parent, $"DataBit_{bit}", new Vector2(0.25f, y), new Vector2(0.75f, y), bit % 2 == 0 ? CpsCyan : CpsBlue, 5f);
            TMP_Text label = CreateText(parent, $"D{bit}", $"D{bit}", new Vector2(0.47f, y - 0.028f), new Vector2(0.53f, y + 0.028f), 21, TextAlignmentOptions.Center);
            ConfigureCpsText(label, 22f, 20f);
        }
        TMP_Text note = CreateText(parent, "PinNote", "one transfer carries many bits, but every lane needs a pin and routed wire", new Vector2(0.16f, 0.08f), new Vector2(0.84f, 0.23f), 29, TextAlignmentOptions.Center);
        ConfigureCpsText(note, 29f, 25f);
    }

    private static void BuildCpsSerialBus(Transform parent)
    {
        CreateCpsBlock(parent, "Source", "CONTROLLER", "serial transmitter", new Vector2(0.035f, 0.38f), new Vector2(0.25f, 0.82f), CpsPurple);
        CreateCpsBlock(parent, "Target", "PERIPHERAL", "serial receiver", new Vector2(0.75f, 0.38f), new Vector2(0.965f, 0.82f), CpsGreen);
        CreateLine(parent, "SerialWire", new Vector2(0.25f, 0.58f), new Vector2(0.75f, 0.58f), CpsCyan, 10f);
        string[] fields = { "START", "DATA\n1 0 1 1 0 0 1 0", "optional\nPARITY", "STOP" };
        float[] widths = { 0.085f, 0.205f, 0.105f, 0.075f };
        Color[] colors = { CpsOrange, CpsCyan, CpsPurple, CpsGreen };
        float left = 0.265f;
        for (int i = 0; i < fields.Length; i++)
        {
            RectTransform field = CreatePanel(parent, $"FrameField_{i}", new Vector2(left, 0.63f), new Vector2(left + widths[i] - 0.004f, 0.80f), colors[i]);
            TMP_Text text = CreateText(field, "Text", fields[i], new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f), i == 1 ? 25 : 23, TextAlignmentOptions.Center);
            ConfigureCpsText(text, i == 1 ? 25f : 23f, i == 1 ? 22f : 20f);
            left += widths[i];
        }
        TMP_Text time = CreateText(parent, "TimeLabel", "bits move over time at an agreed baud rate", new Vector2(0.26f, 0.31f), new Vector2(0.74f, 0.47f), 28, TextAlignmentOptions.Center);
        ConfigureCpsText(time, 28f, 24f);
        TMP_Text wires = CreateText(parent, "WireBenefit", "few signal wires -> smaller pin budget and simpler routing", new Vector2(0.16f, 0.08f), new Vector2(0.84f, 0.23f), 29, TextAlignmentOptions.Center);
        ConfigureCpsText(wires, 29f, 25f);
    }

    private static void BuildCpsSpiTopology(Transform parent)
    {
        RectTransform asyncPanel = CreatePanel(parent, "AsyncSerial", new Vector2(0.015f, 0.06f), new Vector2(0.31f, 0.95f), new Color(0.075f, 0.10f, 0.13f, 1f));
        TMP_Text asyncTitle = CreateText(asyncPanel, "Title", "ASYNC SERIAL", new Vector2(0.08f, 0.84f), new Vector2(0.92f, 0.96f), 28, TextAlignmentOptions.Center);
        ConfigureCpsText(asyncTitle, 28f, 25f);
        string[] frameParts = { "S", "0", "1", "2", "3", "4", "5", "6", "7", "P", "T" };
        for (int i = 0; i < frameParts.Length; i++)
        {
            float left = 0.035f + i * 0.085f;
            Color color = i == 0 ? CpsGreen : i == frameParts.Length - 1 ? CpsRed : i == frameParts.Length - 2 ? CpsPurple : CpsCyan;
            RectTransform bit = CreatePanel(asyncPanel, $"Frame_{i}", new Vector2(left, 0.48f), new Vector2(left + 0.075f, 0.66f), Color.Lerp(new Color(0.06f, 0.08f, 0.11f, 1f), color, 0.52f));
            TMP_Text bitText = CreateText(bit, "Text", frameParts[i], new Vector2(0.03f, 0.08f), new Vector2(0.97f, 0.92f), 20, TextAlignmentOptions.Center);
            ConfigureCpsText(bitText, 20f, 20f);
        }
        TMP_Text frameLegend = CreateText(asyncPanel, "FrameLegend", "START | DATA BITS | PARITY? | STOP", new Vector2(0.03f, 0.69f), new Vector2(0.97f, 0.82f), 20, TextAlignmentOptions.Center);
        ConfigureCpsText(frameLegend, 20f, 20f);
        TMP_Text asyncRule = CreateText(asyncPanel, "Rule", "agreed baud rate\nno shared clock", new Vector2(0.10f, 0.17f), new Vector2(0.90f, 0.40f), 27, TextAlignmentOptions.Center);
        ConfigureCpsText(asyncRule, 27f, 23f);
        asyncRule.color = new Color(0.84f, 0.92f, 0.98f, 1f);

        RectTransform spi = CreatePanel(parent, "Spi", new Vector2(0.33f, 0.035f), new Vector2(0.985f, 0.965f), new Color(0.065f, 0.087f, 0.112f, 1f));
        TMP_Text spiTitle = CreateText(spi, "Title", "SPI: ONE MASTER, ONE OR MORE SLAVES", new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.98f), 28, TextAlignmentOptions.Center);
        ConfigureCpsText(spiTitle, 28f, 24f);
        CreateCpsBlock(spi, "Master", "MASTER", "provides clock and selects one slave", new Vector2(0.025f, 0.18f), new Vector2(0.24f, 0.82f), CpsPurple);

        float[] slaveCenters = { 0.76f, 0.53f, 0.30f };
        for (int i = 0; i < slaveCenters.Length; i++)
        {
            bool selected = i == 1;
            CreateCpsBlock(
                spi,
                $"Slave_{i + 1}",
                $"SLAVE {i + 1}",
                selected ? "CS2 active" : "CS inactive",
                new Vector2(0.79f, slaveCenters[i] - 0.09f),
                new Vector2(0.975f, slaveCenters[i] + 0.09f),
                selected ? CpsGreen : new Color(0.24f, 0.31f, 0.38f, 1f));
        }

        Color inactiveLine = new Color(0.35f, 0.42f, 0.48f, 0.78f);
        float[] trunkXs = { 0.55f, 0.62f, 0.69f };
        Color[] signalColors = { CpsGreen, CpsCyan, CpsPurple };
        string[] signalNames = { "SCLK", "MOSI", "MISO" };
        float[] masterYs = { 0.76f, 0.64f, 0.52f };
        for (int signal = 0; signal < signalNames.Length; signal++)
        {
            float trunkX = trunkXs[signal];
            float masterY = masterYs[signal];
            if (signal < 2)
            {
                CreateCpsFlowLine(spi, signalNames[signal] + "FromMaster", new Vector2(0.24f, masterY), new Vector2(trunkX, masterY), signalColors[signal], 5f);
            }
            else
            {
                CreateCpsFlowLine(spi, signalNames[signal] + "ToMaster", new Vector2(trunkX, masterY), new Vector2(0.24f, masterY), signalColors[signal], 5f);
            }
            CreateLine(spi, signalNames[signal] + "SharedTrunk", new Vector2(trunkX, 0.24f), new Vector2(trunkX, 0.82f), signalColors[signal], 4f);
            RectTransform labelPanel = CreatePanel(spi, signalNames[signal] + "Badge", new Vector2(0.29f, masterY - 0.04f), new Vector2(0.40f, masterY + 0.04f), new Color(0.045f, 0.065f, 0.09f, 1f));
            TMP_Text label = CreateText(labelPanel, "Text", signalNames[signal], new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.94f), 24, TextAlignmentOptions.Center);
            ConfigureCpsText(label, 24f, 21f);
            label.color = signalColors[signal];
            for (int slave = 0; slave < slaveCenters.Length; slave++)
            {
                float branchY = slaveCenters[slave] + (signal == 0 ? 0.052f : signal == 2 ? -0.052f : 0f);
                Color branchColor = slave == 1 || signal < 2 ? signalColors[signal] : inactiveLine;
                if (signal < 2)
                {
                    CreateCpsFlowLine(spi, $"{signalNames[signal]}ToSlave_{slave + 1}", new Vector2(trunkX, branchY), new Vector2(0.79f, branchY), branchColor, 4f);
                }
                else
                {
                    CreateCpsFlowLine(spi, $"{signalNames[signal]}FromSlave_{slave + 1}", new Vector2(0.79f, branchY), new Vector2(trunkX, branchY), branchColor, 4f);
                }
            }
        }

        Color[] csColors = { inactiveLine, CpsOrange, inactiveLine };
        for (int i = 0; i < slaveCenters.Length; i++)
        {
            float targetY = slaveCenters[i] - 0.078f;
            CreateCpsFlowLine(spi, $"CS{i + 1}", new Vector2(0.24f, targetY), new Vector2(0.79f, targetY), csColors[i], i == 1 ? 5f : 3f);
            RectTransform csBadge = CreatePanel(spi, $"CS{i + 1}Badge", new Vector2(0.43f, targetY - 0.033f), new Vector2(0.50f, targetY + 0.033f), new Color(0.045f, 0.065f, 0.09f, 1f));
            TMP_Text csLabel = CreateText(csBadge, "Text", $"CS{i + 1}", new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f), 21, TextAlignmentOptions.Center);
            ConfigureCpsText(csLabel, 21f, 20f);
            csLabel.color = csColors[i];
        }

        TMP_Text duplex = CreateText(spi, "FullDuplex", "FULL-DUPLEX: MOSI -> and MISO <- simultaneously", new Vector2(0.18f, 0.07f), new Vector2(0.94f, 0.16f), 25, TextAlignmentOptions.Center);
        ConfigureCpsText(duplex, 25f, 22f);
        duplex.color = new Color(0.86f, 0.95f, 1f, 1f);
    }

    private static void BuildCpsTimerModes(Transform parent)
    {
        RectTransform counter = CreatePanel(parent, "ClockCounter", new Vector2(0.025f, 0.67f), new Vector2(0.975f, 0.975f), new Color(0.075f, 0.10f, 0.13f, 1f));
        TMP_Text counterTitle = CreateText(counter, "Title", "CLOCK TICKS DRIVE A COUNTER", new Vector2(0.03f, 0.72f), new Vector2(0.97f, 0.94f), 29, TextAlignmentOptions.Center);
        ConfigureCpsText(counterTitle, 29f, 25f);
        for (int i = 0; i < 8; i++)
        {
            float left = 0.09f + i * 0.105f;
            RectTransform tick = CreatePanel(counter, $"Count_{i}", new Vector2(left, 0.16f), new Vector2(left + 0.082f, 0.60f), i == 7 ? CpsOrange : CpsCyan);
            TMP_Text text = CreateText(tick, "Text", i.ToString(), Vector2.zero, Vector2.one, 31, TextAlignmentOptions.Center);
            ConfigureCpsText(text, 31f, 27f);
        }

        RectTransform oneShot = CreateCpsChart(parent, "OneShot", new Vector2(0.025f, 0.035f), new Vector2(0.49f, 0.63f), "output", "time");
        TMP_Text oneTitle = CreateText(oneShot, "Title", "ONE-SHOT: one interval, then stop", new Vector2(0.07f, 0.82f), new Vector2(0.93f, 0.96f), 27, TextAlignmentOptions.Center);
        ConfigureCpsText(oneTitle, 27f, 24f);
        DrawCpsPolyline(oneShot, "OnePulse", new[] { new Vector2(0.12f, 0.26f), new Vector2(0.28f, 0.26f), new Vector2(0.28f, 0.64f), new Vector2(0.58f, 0.64f), new Vector2(0.58f, 0.26f), new Vector2(0.90f, 0.26f) }, CpsOrange, 7f);

        RectTransform reload = CreateCpsChart(parent, "AutoReload", new Vector2(0.51f, 0.035f), new Vector2(0.975f, 0.63f), "event", "time");
        TMP_Text reloadTitle = CreateText(reload, "Title", "AUTO-RELOAD: repeated equal intervals", new Vector2(0.07f, 0.82f), new Vector2(0.93f, 0.96f), 27, TextAlignmentOptions.Center);
        ConfigureCpsText(reloadTitle, 27f, 24f);
        Vector2[] pulses =
        {
            new Vector2(0.12f, 0.26f), new Vector2(0.24f, 0.26f), new Vector2(0.24f, 0.62f), new Vector2(0.30f, 0.62f), new Vector2(0.30f, 0.26f),
            new Vector2(0.46f, 0.26f), new Vector2(0.46f, 0.62f), new Vector2(0.52f, 0.62f), new Vector2(0.52f, 0.26f),
            new Vector2(0.68f, 0.26f), new Vector2(0.68f, 0.62f), new Vector2(0.74f, 0.62f), new Vector2(0.74f, 0.26f), new Vector2(0.90f, 0.26f)
        };
        DrawCpsPolyline(reload, "PeriodicPulses", pulses, CpsGreen, 7f);
    }

    private static void BuildCpsTimerCaptureCompare(Transform parent)
    {
        RectTransform capture = CreateCpsChart(parent, "InputCapture", new Vector2(0.025f, 0.50f), new Vector2(0.975f, 0.975f), "signal", "counter time");
        TMP_Text captureTitle = CreateText(capture, "Title", "INPUT CAPTURE: external edge latches the current count", new Vector2(0.18f, 0.82f), new Vector2(0.95f, 0.96f), 28, TextAlignmentOptions.Center);
        ConfigureCpsText(captureTitle, 28f, 24f);
        DrawCpsPolyline(capture, "InputEdge", new[] { new Vector2(0.10f, 0.27f), new Vector2(0.47f, 0.27f), new Vector2(0.47f, 0.68f), new Vector2(0.90f, 0.68f) }, CpsCyan, 7f);
        CreateLine(capture, "CaptureMoment", new Vector2(0.47f, 0.16f), new Vector2(0.47f, 0.76f), CpsYellow, 5f);
        CreateCpsTransitionLabel(capture, "CapturedValue", "edge arrives\n-> timer count 7421 is latched", new Vector2(0.68f, 0.46f), new Vector2(0.18f, 0.11f), 22f, 20f);

        RectTransform compare = CreateCpsChart(parent, "OutputCompare", new Vector2(0.025f, 0.025f), new Vector2(0.49f, 0.46f), "output", "count");
        TMP_Text compareTitle = CreateText(compare, "Title", "OUTPUT COMPARE\npreset count changes output", new Vector2(0.10f, 0.73f), new Vector2(0.94f, 0.96f), 25, TextAlignmentOptions.Center);
        ConfigureCpsText(compareTitle, 25f, 20f);
        DrawCpsPolyline(compare, "CompareEdge", new[] { new Vector2(0.12f, 0.26f), new Vector2(0.53f, 0.26f), new Vector2(0.53f, 0.66f), new Vector2(0.88f, 0.66f) }, CpsPurple, 7f);
        CreateCpsTransitionLabel(compare, "Match", "preset reached -> output changes", new Vector2(0.54f, 0.59f), new Vector2(0.34f, 0.09f), 22f, 20f);

        RectTransform pwm = CreateCpsChart(parent, "Pwm", new Vector2(0.51f, 0.025f), new Vector2(0.975f, 0.46f), "output", "time");
        TMP_Text pwmTitle = CreateText(pwm, "Title", "PWM\nrepeated compare sets duty cycle", new Vector2(0.12f, 0.73f), new Vector2(0.94f, 0.96f), 25, TextAlignmentOptions.Center);
        ConfigureCpsText(pwmTitle, 25f, 20f);
        DrawCpsPolyline(pwm, "PwmWave", new[]
        {
            new Vector2(0.10f,0.25f), new Vector2(0.10f,0.65f), new Vector2(0.28f,0.65f), new Vector2(0.28f,0.25f),
            new Vector2(0.42f,0.25f), new Vector2(0.42f,0.65f), new Vector2(0.60f,0.65f), new Vector2(0.60f,0.25f),
            new Vector2(0.74f,0.25f), new Vector2(0.74f,0.65f), new Vector2(0.88f,0.65f), new Vector2(0.88f,0.25f)
        }, CpsOrange, 7f);
    }

    private static void BuildCpsPolling(Transform parent)
    {
        string[] labels = { "READ INPUT", "EVENT?", "NO: OTHER WORK", "REPEAT" };
        Color[] colors = { CpsCyan, CpsOrange, CpsGreen, CpsPurple };
        Vector2[] positions = { new Vector2(0.18f, 0.67f), new Vector2(0.50f, 0.67f), new Vector2(0.82f, 0.67f), new Vector2(0.50f, 0.27f) };
        for (int i = 0; i < positions.Length; i++)
        {
            CreateCpsBlock(parent, $"Poll_{i}", labels[i], i == 1 ? "check every pass" : "CPU executes this step", positions[i] - new Vector2(0.115f, 0.15f), positions[i] + new Vector2(0.115f, 0.15f), colors[i]);
        }
        CreateCpsFlowLine(parent, "ReadToCheck", new Vector2(0.295f, 0.67f), new Vector2(0.385f, 0.67f), CpsCyan, 7f);
        CreateCpsFlowLine(parent, "CheckToWork", new Vector2(0.615f, 0.67f), new Vector2(0.705f, 0.67f), CpsOrange, 7f);
        CreateCpsFlowLine(parent, "WorkToRepeat", new Vector2(0.75f, 0.52f), new Vector2(0.60f, 0.36f), CpsGreen, 7f);
        CreateLine(parent, "RepeatLeft", new Vector2(0.385f, 0.27f), new Vector2(0.18f, 0.27f), CpsPurple, 7f);
        CreateCpsFlowLine(parent, "RepeatUp", new Vector2(0.18f, 0.27f), new Vector2(0.18f, 0.52f), CpsPurple, 7f);
        RectTransform waiting = CreatePanel(parent, "WaitingEvent", new Vector2(0.28f, 0.05f), new Vector2(0.72f, 0.17f), new Color(0.17f, 0.08f, 0.09f, 1f));
        TMP_Text waitText = CreateText(waiting, "Text", "an event that arrives just after a check waits for the next pass", new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), 26, TextAlignmentOptions.Center);
        ConfigureCpsText(waitText, 26f, 23f);
    }

    private static void BuildCpsInterruptLifecycle(Transform parent)
    {
        float[] lefts = { 0.035f, 0.285f, 0.535f, 0.785f };
        string[] titles = { "EVENT / IRQ", "SAVE CONTEXT", "RUN ISR", "RESTORE / RESUME" };
        string[] details =
        {
            "a peripheral requests attention",
            "finish the instruction and preserve main state",
            "perform bounded urgent service",
            "restore main state and continue"
        };
        Color[] colors = { CpsRed, CpsPurple, CpsOrange, CpsGreen };
        for (int i = 0; i < 3; i++)
        {
            CreateCpsFlowLine(parent, $"LifecycleArrow_{i}", new Vector2(lefts[i] + 0.18f, 0.64f), new Vector2(lefts[i + 1], 0.64f), colors[i + 1], 7f);
        }
        for (int i = 0; i < titles.Length; i++)
        {
            CreateCpsBlock(parent, $"Lifecycle_{i}", titles[i], details[i], new Vector2(lefts[i], 0.30f), new Vector2(lefts[i] + 0.18f, 0.82f), colors[i]);
        }
    }

    private static void BuildCpsFaultMethods(Transform parent, CpsCardDefinition[] cards)
    {
        RectTransform chain = CreatePanel(parent, "FaultChain", new Vector2(0.025f, 0.61f), new Vector2(0.975f, 0.975f), new Color(0.15f, 0.08f, 0.09f, 1f));
        string[] stages = { "FAULT", "BAD STATE / DATA", "WRONG DECISION", "PHYSICAL HAZARD" };
        for (int i = 0; i < 3; i++)
        {
            CreateCpsFlowLine(chain, $"FaultArrow_{i}", new Vector2(0.22f + i * 0.25f, 0.50f), new Vector2(0.28f + i * 0.25f, 0.50f), CpsRed, 7f);
        }
        for (int i = 0; i < stages.Length; i++)
        {
            RectTransform stage = CreatePanel(chain, $"Stage_{i}", new Vector2(0.02f + i * 0.25f, 0.22f), new Vector2(0.22f + i * 0.25f, 0.78f), i < 2 ? CpsOrange : CpsRed);
            TMP_Text text = CreateText(stage, "Text", stages[i], new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f), 27, TextAlignmentOptions.Center);
            ConfigureCpsText(text, 27f, 23f);
        }
        RectTransform methods = CreatePanel(parent, "ProtectionMethods", new Vector2(0.025f, 0.025f), new Vector2(0.975f, 0.57f), new Color(0.075f, 0.10f, 0.13f, 1f));
        BuildCpsCardStrip(methods, cards, 0.05f, 0.95f);
    }

    private static void BuildCpsTmrFailSafe(Transform parent, CpsCardDefinition[] cards)
    {
        float[] ys = { 0.78f, 0.55f, 0.32f };
        for (int i = 0; i < 3; i++)
        {
            CreateCpsConceptCard(parent, $"Replica_{i}", cards[i], new Vector2(0.04f, ys[i] - 0.10f), new Vector2(0.28f, ys[i] + 0.10f), true);
            CreateCpsFlowLine(parent, $"ReplicaLine_{i}", new Vector2(0.28f, ys[i]), new Vector2(0.48f, 0.55f), cards[i].accent, 6f);
        }
        CreateCpsConceptCard(parent, "Voter", cards[3], new Vector2(0.48f, 0.36f), new Vector2(0.70f, 0.74f), false);
        CreateCpsFlowLine(parent, "VotedCommand", new Vector2(0.70f, 0.55f), new Vector2(0.82f, 0.55f), CpsGreen, 8f);
        CreateCpsBlock(parent, "Command", "VOTED COMMAND", "continue if majority is trusted", new Vector2(0.82f, 0.38f), new Vector2(0.97f, 0.72f), CpsGreen);

        CreateLine(parent, "FaultDown", new Vector2(0.59f, 0.36f), new Vector2(0.59f, 0.16f), CpsRed, 7f);
        CreateCpsFlowLine(parent, "SafePath", new Vector2(0.59f, 0.16f), new Vector2(0.78f, 0.16f), CpsRed, 7f);
        RectTransform safe = CreatePanel(parent, "SafeState", new Vector2(0.78f, 0.05f), new Vector2(0.97f, 0.27f), CpsRed);
        TMP_Text safeText = CreateText(safe, "Text", "FAIL-SAFE\npredefined safe state", new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), 27, TextAlignmentOptions.Center);
        ConfigureCpsText(safeText, 27f, 23f);
    }

    private static void BuildCpsRequirementDimensions(Transform parent, CpsCardDefinition[] cards)
    {
        RectTransform timeline = CreatePanel(parent, "TimingAxis", new Vector2(0.025f, 0.68f), new Vector2(0.975f, 0.975f), new Color(0.075f, 0.10f, 0.13f, 1f));
        CreateLine(timeline, "TimeLine", new Vector2(0.08f, 0.47f), new Vector2(0.92f, 0.47f), CpsCyan, 7f);
        string[] marks = { "sample", "compute", "decide <= 5 ms", "act" };
        for (int i = 0; i < marks.Length; i++)
        {
            float x = 0.12f + i * 0.25f;
            CreateMarker(timeline, $"Mark_{i}", new Vector2(x, 0.47f), 18f, i == 2 ? CpsRed : CpsCyan);
            TMP_Text label = CreateText(timeline, $"Label_{i}", marks[i], new Vector2(x - 0.10f, 0.57f), new Vector2(x + 0.10f, 0.88f), 24, TextAlignmentOptions.Center);
            ConfigureCpsText(label, 24f, 21f);
        }
        RectTransform dimensions = CreatePanel(parent, "Dimensions", new Vector2(0.025f, 0.025f), new Vector2(0.975f, 0.64f), new Color(0.075f, 0.10f, 0.13f, 1f));
        BuildCpsCardStrip(dimensions, cards, 0.04f, 0.96f);
    }

    private static void BuildCpsEvidenceFlow(Transform parent, CpsCardDefinition[] cards)
    {
        RectTransform trace = CreatePanel(parent, "Traceability", new Vector2(0.025f, 0.60f), new Vector2(0.975f, 0.975f), new Color(0.075f, 0.10f, 0.13f, 1f));
        string[] stages = { "REQUIREMENT", "TEST METHOD", "METRIC", "PASS / FAIL" };
        string[] details = { "what must be true", "setup + stimulus", "measured evidence", "compare with limit" };
        Color[] colors = { CpsPurple, CpsCyan, CpsOrange, CpsGreen };
        for (int i = 0; i < 3; i++)
        {
            CreateCpsFlowLine(trace, $"EvidenceArrow_{i}", new Vector2(0.23f + i * 0.25f, 0.50f), new Vector2(0.27f + i * 0.25f, 0.50f), colors[i + 1], 7f);
        }
        for (int i = 0; i < stages.Length; i++)
        {
            CreateCpsBlock(trace, $"Evidence_{i}", stages[i], details[i], new Vector2(0.02f + i * 0.25f, 0.16f), new Vector2(0.23f + i * 0.25f, 0.84f), colors[i]);
        }
        RectTransform methods = CreatePanel(parent, "TestFamilies", new Vector2(0.025f, 0.025f), new Vector2(0.975f, 0.56f), new Color(0.075f, 0.10f, 0.13f, 1f));
        BuildCpsCardStrip(methods, cards, 0.04f, 0.96f);
    }

    private static void BuildCpsHilLoop(Transform parent)
    {
        CreateCpsBlock(parent, "RealController", "REAL CONTROLLER", "production hardware + code", new Vector2(0.06f, 0.45f), new Vector2(0.34f, 0.83f), CpsGreen);
        CreateCpsBlock(parent, "IoInterface", "REAL I/O TIMING", "signals at controller pins", new Vector2(0.39f, 0.45f), new Vector2(0.61f, 0.83f), CpsCyan);
        CreateCpsBlock(parent, "SimulatedPlant", "SIMULATED PLANT", "real-time dynamics + faults", new Vector2(0.66f, 0.45f), new Vector2(0.94f, 0.83f), CpsPurple);
        CreateCpsFlowLine(parent, "ControllerCommand", new Vector2(0.34f, 0.67f), new Vector2(0.39f, 0.67f), CpsOrange, 8f);
        CreateCpsFlowLine(parent, "IoToPlant", new Vector2(0.61f, 0.67f), new Vector2(0.66f, 0.67f), CpsOrange, 8f);
        CreateLine(parent, "FeedbackDown", new Vector2(0.80f, 0.45f), new Vector2(0.80f, 0.25f), CpsCyan, 7f);
        CreateLine(parent, "FeedbackBack", new Vector2(0.80f, 0.25f), new Vector2(0.20f, 0.25f), CpsCyan, 7f);
        CreateCpsFlowLine(parent, "FeedbackUp", new Vector2(0.20f, 0.25f), new Vector2(0.20f, 0.45f), CpsCyan, 7f);
        TMP_Text feedback = CreateText(parent, "FeedbackLabel", "simulated sensors return realistic feedback and injected faults", new Vector2(0.23f, 0.275f), new Vector2(0.77f, 0.40f), 27, TextAlignmentOptions.Center);
        ConfigureCpsText(feedback, 27f, 23f);
        RectTransform noMachine = CreatePanel(parent, "NoRealMachine", new Vector2(0.29f, 0.025f), new Vector2(0.71f, 0.13f), new Color(0.17f, 0.08f, 0.09f, 1f));
        TMP_Text noMachineText = CreateText(noMachine, "Text", "the real machine is not exposed", new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), 26, TextAlignmentOptions.Center);
        ConfigureCpsText(noMachineText, 26f, 23f);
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

    private static void ConfigureCpsExplanationTexture(string assetPath)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            return;
        }

        bool changed = importer.textureType != TextureImporterType.Default
            || importer.textureCompression != TextureImporterCompression.Uncompressed
            || importer.mipmapEnabled
            || importer.npotScale != TextureImporterNPOTScale.None
            || importer.wrapMode != TextureWrapMode.Clamp
            || importer.maxTextureSize < 2048;
        if (!changed)
        {
            return;
        }

        importer.textureType = TextureImporterType.Default;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.maxTextureSize = 2048;
        importer.SaveAndReimport();
    }

    private static void BuildCpsExplanationScene(Transform parent, CpsScreenDefinition definition, string sceneAssetPath)
    {
        // A full-resolution dark infographic carries the explanation; the bottom guide remains editable.
        RectTransform imageFrame = CreatePanel(parent, "ExplanationScene", new Vector2(0.008f, 0.012f), new Vector2(0.992f, 0.988f), new Color(0.025f, 0.04f, 0.055f, 1f));
        imageFrame.gameObject.AddComponent<RectMask2D>();
        Vector2 imageOffset = GetCpsExplanationImageOffset(definition.stepId);
        CreateCpsExplanationSceneImage(imageFrame, "SceneImage", sceneAssetPath, Vector2.zero, Vector2.one, imageOffset);
        if (string.Equals(definition.stepId, "cps_reliability_parity_error_codes", StringComparison.Ordinal))
        {
            CreateCpsParityFlipFrame(imageFrame);
        }

        float guideTop = string.Equals(definition.stepId, "cps_testing_hil", StringComparison.Ordinal)
            ? 0.17f
            : string.Equals(definition.stepId, "cps_numbers_twos_complement", StringComparison.Ordinal)
                ? 0.19f
                : 0.245f;
        RectTransform guide = CreatePanel(parent, "EditableExplanation", new Vector2(0.022f, 0.018f), new Vector2(0.978f, guideTop), new Color(0.055f, 0.078f, 0.105f, 0.985f));
        Outline guideOutline = guide.gameObject.AddComponent<Outline>();
        guideOutline.effectColor = new Color(0.24f, 0.70f, 0.90f, 0.52f);
        guideOutline.effectDistance = new Vector2(1.5f, -1.5f);
        CpsCardDefinition[] rows = GetCpsExplanationRows(definition);
        int rowCount = Mathf.Max(1, rows.Length);
        const float outer = 0.014f;
        const float gap = 0.012f;
        float width = (1f - outer * 2f - gap * Mathf.Max(0, rowCount - 1)) / rowCount;
        for (int i = 0; i < rows.Length; i++)
        {
            float left = outer + i * (width + gap);
            CreateCpsExplanationRow(guide, $"Explanation_{i}", rows[i], new Vector2(left, 0.06f), new Vector2(left + width, 0.94f));
        }
    }

    private static void CreateCpsParityFlipFrame(Transform parent)
    {
        // The generated parity image deliberately contains no selection frame.
        // Keep the highlight editable in Unity so its position and padding can be tuned in Inspector.
        GameObject frameObject = new GameObject("OneBitFlipFrame", typeof(RectTransform));
        RectTransform frame = frameObject.GetComponent<RectTransform>();
        frame.SetParent(parent, false);
        frame.anchorMin = new Vector2(0.372f, 0.585f);
        frame.anchorMax = new Vector2(0.421f, 0.715f);
        frame.offsetMin = Vector2.zero;
        frame.offsetMax = Vector2.zero;

        const int horizontalDashCount = 4;
        const int verticalDashCount = 3;
        const float horizontalDashLength = 0.15f;
        const float verticalDashLength = 0.18f;
        const float horizontalThickness = 0.065f;
        const float verticalThickness = 0.075f;

        for (int i = 0; i < horizontalDashCount; i++)
        {
            float start = 0.025f + i * 0.25f;
            CreatePanel(frame, $"TopDash_{i}", new Vector2(start, 1f - horizontalThickness), new Vector2(start + horizontalDashLength, 1f), CpsRed);
            CreatePanel(frame, $"BottomDash_{i}", new Vector2(start, 0f), new Vector2(start + horizontalDashLength, horizontalThickness), CpsRed);
        }

        for (int i = 0; i < verticalDashCount; i++)
        {
            float start = 0.055f + i * 0.32f;
            CreatePanel(frame, $"LeftDash_{i}", new Vector2(0f, start), new Vector2(verticalThickness, start + verticalDashLength), CpsRed);
            CreatePanel(frame, $"RightDash_{i}", new Vector2(1f - verticalThickness, start), new Vector2(1f, start + verticalDashLength), CpsRed);
        }
    }

    private static Vector2 GetCpsExplanationImageOffset(string stepId)
    {
        switch (stepId)
        {
            case "cps_fsm_elements":
            case "cps_fsm_traffic_light_example":
                return new Vector2(0f, 120f);
            case "cps_von_neumann_cycle_bottleneck":
                return new Vector2(0f, 90f);
            case "cps_numbers_twos_complement":
                return new Vector2(0f, 120f);
            case "cps_numbers_overflow_safety":
                return new Vector2(0f, 100f);
            case "cps_interrupts_architectures":
                return new Vector2(0f, 70f);
            case "cps_testing_hil":
                return new Vector2(0f, 132f);
            default:
                return Vector2.zero;
        }
    }

    private static CpsCardDefinition[] GetCpsExplanationRows(CpsScreenDefinition definition)
    {
        switch (definition.stepId)
        {
            case "cps_overview_loop":
                return new[]
                {
                    Card("Physical environment", "Greenhouse climate and soil vary.", CpsGreen),
                    Card("Sensors", "Measure temperature, humidity, and moisture.", CpsCyan),
                    Card("Controller", "Compare readings with target conditions.", CpsPurple),
                    Card("Actuators", "Ventilate, heat, and irrigate.", CpsOrange)
                };
            case "cps_sampling_quantization_aliasing":
                return new[]
                {
                    Card("Continuous signal", "Exists between every observation.", CpsGreen),
                    Card("Sample + quantize", "Select times, then round values to codes.", CpsCyan),
                    Card("Aliasing", "Too few samples create a false slow pattern.", CpsRed)
                };
            case "cps_fsm_elements":
                return new[]
                {
                    Card("State", "One active operating mode.", CpsPurple),
                    Card("Input", "An event or condition enables change.", CpsCyan),
                    Card("Transition", "A directed move between states.", CpsOrange),
                    Card("Output", "Behavior commanded in a state.", CpsGreen)
                };
            case "cps_von_neumann_architecture":
                return new[]
                {
                    Card("CPU", "Control Unit and ALU execute the program.", CpsPurple),
                    Card("Shared memory", "Instructions and data share storage.", CpsBlue),
                    Card("I/O and buses", "Move signals among CPU, memory, and devices.", CpsGreen)
                };
            case "cps_reliability_unused_state_codes":
                return new[]
                {
                    Card("State register", "Holds the current FSM code.", CpsCyan),
                    Card("Unused code", "Noise creates an illegal encoding.", CpsRed),
                    Card("Detection", "Recognize every unused code.", CpsPurple),
                    Card("Recovery", "Enter a defined error or safe state.", CpsGreen)
                };
            case "cps_reliability_parity_error_codes":
                return new[]
                {
                    Card("Data word", "Carries information bits.", CpsCyan),
                    Card("Check bit", "Adds redundant parity information.", CpsPurple),
                    Card("Mismatch", "A flipped bit changes recomputed parity.", CpsRed),
                    Card("Detection only", "Reject or recover; parity does not correct.", CpsOrange)
                };
            case "cps_reliability_tmr":
                return new[]
                {
                    Card("Three replicas", "Compute the same command independently.", CpsCyan),
                    Card("One disagreement", "One output differs from the other two.", CpsRed),
                    Card("2-of-3 voter", "Select the majority result.", CpsOrange),
                    Card("Voted command", "Continue with the qualified majority.", CpsGreen)
                };
            case "cps_reliability_fail_safe":
                return new[]
                {
                    Card("Loss of trust", "Continued operation is unsafe.", CpsRed),
                    Card("Fault monitor", "Recognize the defined trigger.", CpsCyan),
                    Card("Safe action", "Remove power and stop controllably.", CpsOrange),
                    Card("Safe state", "Reach a stable physical condition.", CpsGreen)
                };
            case "cps_requirements_autonomy_safety":
                return new[]
                {
                    Card("Monitor", "A person decides and acts.", CpsCyan),
                    Card("Advise", "The system recommends; a person approves.", CpsBlue),
                    Card("Auto-act", "The controller decides and acts.", CpsPurple),
                    Card("Fail-safe", "Name the trigger, safe state, and deadline.", CpsRed)
                };
            case "cps_testing_hil":
                return new[]
                {
                    Card("Real controller", "Real code + real I/O timing.", CpsGreen),
                    Card("Simulated plant", "Real-time dynamics and injected faults.", CpsPurple),
                    Card("Closed-loop evidence", "Checks behavior against requirements.", CpsCyan),
                    Card("Protected machine", "Hazardous tests stay off the real plant.", CpsRed)
                };
            default:
                return definition.cards ?? new CpsCardDefinition[0];
        }
    }

    private static void CreateCpsExplanationRow(Transform parent, string name, CpsCardDefinition row, Vector2 anchorMin, Vector2 anchorMax)
    {
        Color tint = Color.Lerp(new Color(0.045f, 0.065f, 0.09f, 1f), row.accent, 0.16f);
        tint.a = 0.985f;
        RectTransform panel = CreatePanel(parent, name, anchorMin, anchorMax, tint);
        panel.GetComponent<Image>().raycastTarget = false;
        CreatePanel(panel, "Accent", Vector2.zero, new Vector2(0.024f, 1f), row.accent).GetComponent<Image>().raycastTarget = false;
        TMP_Text title = CreateText(panel, "Title", row.title, new Vector2(0.065f, 0.70f), new Vector2(0.96f, 0.95f), 24, TextAlignmentOptions.TopLeft);
        ConfigureCpsText(title, 24f, 20f);
        title.fontStyle = FontStyles.Bold;
        title.overflowMode = TextOverflowModes.Overflow;
        title.color = Color.Lerp(Color.white, row.accent, 0.28f);
        TMP_Text detail = CreateText(panel, "Detail", row.detail, new Vector2(0.065f, 0.10f), new Vector2(0.96f, 0.68f), 21, TextAlignmentOptions.TopLeft);
        ConfigureCpsText(detail, 21f, 20f);
        detail.overflowMode = TextOverflowModes.Overflow;
        detail.color = new Color(0.86f, 0.91f, 0.96f, 1f);
    }

    private static bool CreateCpsExplanationSceneImage(
        Transform parent,
        string name,
        string assetPath,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 anchoredOffset)
    {
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        if (texture == null)
        {
            return false;
        }

        GameObject go = new GameObject(name, typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, Mathf.Clamp(0.5f + anchoredOffset.y / 600f, 0.5f, 0.72f));
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        RawImage image = go.GetComponent<RawImage>();
        image.texture = texture;
        image.uvRect = new Rect(0f, 0f, 1f, 1f);
        image.color = Color.white;
        image.raycastTarget = false;
        AspectRatioFitter fitter = go.GetComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = texture.width / (float)texture.height;
        rect.anchoredPosition = Vector2.zero;
        return true;
    }

    private static RectTransform CreateCpsChart(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, string yLabel, string xLabel)
    {
        RectTransform chart = CreatePanel(parent, name, anchorMin, anchorMax, new Color(0.055f, 0.075f, 0.095f, 1f));
        CreateLine(chart, "XAxis", new Vector2(0.08f, 0.12f), new Vector2(0.94f, 0.12f), new Color(0.74f, 0.82f, 0.90f, 1f), 4f);
        CreateLine(chart, "YAxis", new Vector2(0.08f, 0.12f), new Vector2(0.08f, 0.90f), new Color(0.74f, 0.82f, 0.90f, 1f), 4f);
        if (!string.IsNullOrWhiteSpace(xLabel))
        {
            TMP_Text x = CreateText(chart, "XAxisLabel", xLabel, new Vector2(0.69f, 0.01f), new Vector2(0.94f, 0.12f), 22, TextAlignmentOptions.Right);
            ConfigureCpsText(x, 22f, 20f);
        }
        if (!string.IsNullOrWhiteSpace(yLabel))
        {
            TMP_Text y = CreateText(chart, "YAxisLabel", yLabel, new Vector2(0.01f, 0.78f), new Vector2(0.20f, 0.94f), 22, TextAlignmentOptions.Left);
            ConfigureCpsText(y, 22f, 20f);
        }
        return chart;
    }

    private static void DrawCpsPolyline(Transform parent, string name, Vector2[] points, Color color, float thickness)
    {
        if (points == null)
        {
            return;
        }
        for (int i = 1; i < points.Length; i++)
        {
            CreateLine(parent, $"{name}_{i - 1}", points[i - 1], points[i], color, thickness);
        }
    }

    private static void BuildCpsCardStrip(Transform parent, CpsCardDefinition[] cards, float bottom, float top)
    {
        if (cards == null || cards.Length == 0)
        {
            return;
        }
        const float gap = 0.018f;
        float width = (0.95f - 0.05f - gap * Mathf.Max(0, cards.Length - 1)) / cards.Length;
        for (int i = 0; i < cards.Length; i++)
        {
            float left = 0.05f + i * (width + gap);
            CreateCpsConceptCard(parent, $"StripCard_{i}", cards[i], new Vector2(left, bottom), new Vector2(left + width, top), true);
        }
    }

    private static RectTransform CreateCpsBlock(Transform parent, string name, string title, string detail, Vector2 anchorMin, Vector2 anchorMax, Color color)
    {
        return CreateCpsConceptCard(parent, name, Card(title, detail, color), anchorMin, anchorMax, true);
    }

    private static void CreateCpsFlowLine(Transform parent, string name, Vector2 from, Vector2 to, Color color, float thickness)
    {
        CreateLine(parent, name, from, to, color, thickness);
        CreateCpsArrowHead(parent, name + CpsFlowArrowHeadSuffix, from, to, color, thickness);
    }

    private static void CreateCpsArrowHead(Transform parent, string name, Vector2 from, Vector2 to, Color color, float thickness)
    {
        Vector2 parentSize = GetReferenceSize(parent);
        Vector2 fromPoint = new Vector2((from.x - 0.5f) * parentSize.x, (from.y - 0.5f) * parentSize.y);
        Vector2 toPoint = new Vector2((to.x - 0.5f) * parentSize.x, (to.y - 0.5f) * parentSize.y);
        Vector2 delta = toPoint - fromPoint;
        float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TeachingArrowHeadGraphic), typeof(Outline));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = to;
        rect.anchorMax = to;
        rect.pivot = new Vector2(0.5f, 0.5f);
        ConfigureCpsArrowHeadRect(rect, angle, thickness, Vector2.zero);

        TeachingArrowHeadGraphic arrow = go.GetComponent<TeachingArrowHeadGraphic>();
        arrow.color = color;
        arrow.raycastTarget = false;

        Outline outline = go.GetComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.82f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);
    }

    private static void ConfigureCpsArrowHeadRect(RectTransform rect, float angle, float thickness, Vector2 endpointOffset)
    {
        float length = Mathf.Max(16f, thickness * 2.7f);
        float width = Mathf.Max(18f, thickness * 3.2f);
        float radians = angle * Mathf.Deg2Rad;
        Vector2 direction = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));

        rect.sizeDelta = new Vector2(length, width);
        rect.anchoredPosition = endpointOffset - direction * (length * 0.5f);
        rect.localEulerAngles = new Vector3(0f, 0f, angle);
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

    private static void CreateCpsStateNode(Transform parent, string name, string label, Vector2 center, Color color)
    {
        GameObject node = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline));
        RectTransform rect = node.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(180f, 180f);
        rect.anchoredPosition = NormalizedToAnchored(parent, center);
        Image image = node.GetComponent<Image>();
        image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        image.color = color;
        image.raycastTarget = false;
        Outline outline = node.GetComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.65f);
        outline.effectDistance = new Vector2(3f, -3f);
        TMP_Text text = CreateText(rect, "Label", label, new Vector2(0.10f, 0.12f), new Vector2(0.90f, 0.88f), 27, TextAlignmentOptions.Center);
        ConfigureCpsText(text, 27f, 23f);
        text.color = Color.white;
    }

    private static void CreateCpsTransitionLabel(Transform parent, string name, string textValue, Vector2 center)
    {
        CreateCpsTransitionLabel(parent, name, textValue, center, new Vector2(0.085f, 0.043f));
    }

    private static void CreateCpsTransitionLabel(
        Transform parent,
        string name,
        string textValue,
        Vector2 center,
        Vector2 halfSize,
        float maxFontSize = 23f,
        float minFontSize = 20f)
    {
        RectTransform label = CreatePanel(parent, name, center - halfSize, center + halfSize, new Color(0.10f, 0.13f, 0.17f, 0.96f));
        TMP_Text text = CreateText(label, "Text", textValue, new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.94f), Mathf.RoundToInt(maxFontSize), TextAlignmentOptions.Center);
        ConfigureCpsText(text, maxFontSize, minFontSize);
    }

    private static void CreateCpsLegendEntry(Transform parent, string title, string detail, float centerY, Color color)
    {
        CreatePanel(parent, title + "Color", new Vector2(0.06f, centerY - 0.055f), new Vector2(0.16f, centerY + 0.055f), color);
        TMP_Text text = CreateText(parent, title + "Text", title + "\n" + detail, new Vector2(0.20f, centerY - 0.085f), new Vector2(0.95f, centerY + 0.085f), 23, TextAlignmentOptions.Left);
        ConfigureCpsText(text, 23f, 20f);
    }

    private static void CreateCpsBitGroup(Transform parent, string name, string title, string bits, Vector2 anchorMin, Vector2 anchorMax, Color color)
    {
        RectTransform group = CreatePanel(parent, name, anchorMin, anchorMax, color);
        TMP_Text titleText = CreateText(group, "Title", title, new Vector2(0.05f, 0.58f), new Vector2(0.95f, 0.94f), 29, TextAlignmentOptions.Center);
        ConfigureCpsText(titleText, 29f, 24f);
        TMP_Text bitText = CreateText(group, "Bits", bits, new Vector2(0.05f, 0.12f), new Vector2(0.95f, 0.55f), 30, TextAlignmentOptions.Center);
        ConfigureCpsText(bitText, 30f, 25f);
    }

    private static void CreateCpsEquation(Transform parent, string type, string expression, string result, Color color)
    {
        TMP_Text typeText = CreateText(parent, "Type", type, new Vector2(0.06f, 0.75f), new Vector2(0.94f, 0.94f), 28, TextAlignmentOptions.Center);
        ConfigureCpsText(typeText, 28f, 24f);
        typeText.color = color;
        TMP_Text expressionText = CreateText(parent, "Expression", expression, new Vector2(0.06f, 0.43f), new Vector2(0.94f, 0.73f), 38, TextAlignmentOptions.Center);
        ConfigureCpsText(expressionText, 38f, 30f);
        TMP_Text arrow = CreateText(parent, "Arrow", "wraps to", new Vector2(0.06f, 0.30f), new Vector2(0.94f, 0.45f), 25, TextAlignmentOptions.Center);
        ConfigureCpsText(arrow, 25f, 22f);
        TMP_Text resultText = CreateText(parent, "Result", result, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.31f), 31, TextAlignmentOptions.Center);
        ConfigureCpsText(resultText, 31f, 26f);
        resultText.color = color;
    }
}
#endif
