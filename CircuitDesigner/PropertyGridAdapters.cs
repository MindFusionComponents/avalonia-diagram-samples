using System.ComponentModel;

namespace CircuitDesigner
{
    //Adapter for Resistors (Displays Resistance in Ohms)
    public class ResistorPropertyAdapter
    {
        private readonly ComponentData _componentData;

        public ResistorPropertyAdapter(ComponentData componentData)
        {
            _componentData = componentData;
        }

        [Category("General")]
        public string Name => _componentData.ClassName;

        [Category("Electrical Parameters")]
        [DisplayName("Resistance")]
        [Description("Resistance value in Ohms.")]
        public double Value
        {
            get => _componentData.CustomProperties.Length > 0 ? _componentData.CustomProperties[0] : 100;
            set
            {
                if (_componentData.CustomProperties.Length > 0)
                {
                    _componentData.CustomProperties[0] = value;
                }
            }
        }
    }

    public class CapacitorPropertyAdapter
    {
        private readonly ComponentData _componentData;

        public CapacitorPropertyAdapter(ComponentData componentData)
        {
            _componentData = componentData;
        }

        [Category("General")]
        public string Name => _componentData.ClassName;

        [Category("Electrical Parameters")]
        [DisplayName("Capacitance")]
        [Description("Capacitance value in Microfarads.")]
        public double Value
        {
            get => _componentData.CustomProperties.Length > 0 ? _componentData.CustomProperties[0] : 100;
            set
            {
                if (_componentData.CustomProperties.Length > 0)
                {
                    _componentData.CustomProperties[0] = value;
                }
            }
        }
    }

    public class LEDPropertyAdapter
    {
        private readonly ComponentData _componentData;

        public LEDPropertyAdapter(ComponentData componentData)
        {
            _componentData = componentData;
        }

        [Category("General")]
        public string Name => _componentData.ClassName;

        [Category("Electrical Parameters")]
        [DisplayName("Activation Voltage")]
        [Description("Activation Voltage in Volts")]
        public double Value
        {
            get => _componentData.CustomProperties.Length > 0 ? _componentData.CustomProperties[0] : 3;
            set
            {
                if (_componentData.CustomProperties.Length > 0)
                {
                    _componentData.CustomProperties[0] = value;
                }
            }
        }

        [Category("Electrical Parameters")]
        [DisplayName("Internal Resistance")]
        [Description("Internal resistance of the LED in Ohms")]
        [ReadOnly(true)] //Makes the field grayed out and unchangeable by the user in the PropertyGrid
        public double InternalResistance => 10.0; //Static unchangeable value
    }

    public class LightBulbPropertyAdapter
    {
        private readonly ComponentData _componentData;

        public LightBulbPropertyAdapter(ComponentData componentData)
        {
            _componentData = componentData;
        }

        [Category("General")]
        public string Name => _componentData.ClassName;

        [Category("Electrical Parameters")]
        [DisplayName("Activation Voltage")]
        [Description("Activation Voltage in Volts")]

        public double Value
        {
            get => _componentData.CustomProperties.Length > 0 ? _componentData.CustomProperties[0] : 3;
            set
            {
                if (_componentData.CustomProperties.Length > 0)
                {
                    _componentData.CustomProperties[0] = value;
                }
            }
        }

        [Category("Electrical Parameters")]
        [DisplayName("Internal Resistance")]
        [Description("Internal resistance of the light bulb in Ohms")]
        [ReadOnly(true)] //Makes the field grayed out and unchangeable by the user in the PropertyGrid
        public double InternalResistance => 10.0; //Static unchangeable value
    }

    //Adapter for Batteries (Displays Voltage in Volts)
    public class BatteryPropertyAdapter
    {
        private readonly ComponentData _componentData;

        public BatteryPropertyAdapter(ComponentData componentData)
        {
            _componentData = componentData;
        }

        [Category("General")]
        public string Name => _componentData.ClassName;

        [Category("Electrical Parameters")]
        [DisplayName("Voltage")]
        [Description("Voltage value in Volts.")]
        public double Value
        {
            get => _componentData.CustomProperties.Length > 0 ? _componentData.CustomProperties[0] : 9;
            set
            {
                if (_componentData.CustomProperties.Length > 0)
                {
                    _componentData.CustomProperties[0] = value;
                }
            }
        }

    }

    public class TransistorPropertyAdapter
    {
        private readonly ComponentData _componentData;

        public TransistorPropertyAdapter(ComponentData componentData)
        {
            _componentData = componentData;
        }

        [Category("General")]
        public string Name => _componentData.ClassName;

        [Category("Electrical Parameters")]
        [DisplayName("Amplification Factor")]
        [Description("Coefficient by which the component amplifies output voltage.")]
        public double AmplificationFactor
        {
            get => (_componentData.CustomProperties != null && _componentData.CustomProperties.Length > 0) ? _componentData.CustomProperties[0] : 1;
            set
            {
                if (_componentData.CustomProperties != null && _componentData.CustomProperties.Length > 0)
                {
                    _componentData.CustomProperties[0] = value;
                }
            }
        }

        [Category("Electrical Parameters")]
        [DisplayName("Threshold Voltage")]
        [Description("Voltage in Volts required for the component to activate.")]
        public double ThresholdVoltage
        {
            get => (_componentData.CustomProperties != null && _componentData.CustomProperties.Length > 1) ? _componentData.CustomProperties[1] : 2;
            set
            {
                if (_componentData.CustomProperties != null && _componentData.CustomProperties.Length > 1)
                {
                    _componentData.CustomProperties[1] = value;
                }
            }
        }

        [Category("Electrical Parameters")]
        [DisplayName("Saturation Resistance")]
        [Description("Resistance in Ohms needed for the component to enter saturation mode.")]
        public double SaturationResistance
        {
            get => (_componentData.CustomProperties != null && _componentData.CustomProperties.Length > 2) ? _componentData.CustomProperties[2] : 50;
            set
            {
                if (_componentData.CustomProperties != null && _componentData.CustomProperties.Length > 2)
                {
                    _componentData.CustomProperties[2] = value;
                }
            }
        }
    }
}