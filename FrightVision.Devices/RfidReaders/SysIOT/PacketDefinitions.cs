namespace FrightVision.Devices.RfidReaders.SysIOT
{
    public class PacketDefinitions
    {
        public enum NVconfig
        {
            NVenable = 1,
            NVdisable = 0
        }

        public enum EPCTagType
        {
            _EPCTagType_Standard = 0,
            _EPCTagType_RFM_Temperture = 0x10,
            _EPCTagType_RFM_Moisture = 18,
            _EPCTagType_YEH_Temperture = 0x20,
            _EPCTagType_YEH_Temperture3G = 33,
            _EPCTagType_YEH_Temperture3GSL = 34
        }

        public enum Rfm_SelectType_mode
        {
            _rfm_SelectType_TMP_None = 0,
            _rfm_SelectType_TMP_Calibration = 0x10,
            _rfm_SelectType_TMP_Temperature = 17,
            _rfm_SelectType_TMP_RSSI = 18
        }

        public enum SensorTagAccessFlag
        {
            _SensorTagAccessFlag_NONE = 0,
            _SensorTagAccessFlag_Rfm_Temperature = 1,
            _SensorTagAccessFlag_Rfm_Moisture = 2,
            _SensorTagAccessFlag_YEH_Temperature = 0x10,
            _SensorTagAccessFlag_YEH_Temperature3G = 17,
            _SensorTagAccessFlag_YEH_Temperature3GSL = 18
        }

        

        public const string FRAME_SYSIOT_HEADHEX = "AA";

        public const string FRAME_BEGIN_HEX = "BB";

        public const string FRAME_END_HEX = "7E";

        public const byte FRAME_BEGIN_BYTE = 187;

        public const byte FRAME_END_BYTE = 126;

        public const string FRAME_TYPE_CMD = "00";

        public const string FRAME_TYPE_ANS = "01";

        public const string FRAME_TYPE_INFO = "02";

        public const string CMD_DEBUG = "00";

        public const string CMD_USER_DEFINE = "01";

        public const byte CMD_GET_MODULE_INFO = 0x03;

        public const string CMD_GET_MODULE_INFO_STR = "03";

        public const string CMD_INIT_SFR = "04";

        public const string CMD_READ_ADDR = "05";

        public const string CMD_SET_UART_BAUDRATE = "06";

        public const string CMD_RESTART = "07";

        public const string CMD_POWERDOWN_MODE = "08";

        public const string CMD_SET_SLEEP_TIME = "09";

        public const string CMD_IO_CONTROL = "0A";

        public const string CMD_LOAD_NV_CONFIG = "0B";

        public const string CMD_SAVE_NV_CONFIG = "0C";

        public const byte CMD_TEST_RESET = 0x0F;

        public const string CMD_TEST_RESET_STR = "0F";

        public const string CMD_SET_MODEM_PARA = "12";

        public const string CMD_READ_MODEM_PARA = "13";

        public const string CMD_SET_READER_ENV_MODE = "14";

        public const string CMD_SCAN_JAMMER = "15";

        public const string CMD_SCAN_RSSI = "16";

        public const string CMD_AUTO_ADJUST_CH = "17";

        public const byte MISC_CONFIG = 0x20;

        public const byte CMD_READER_FIRMWARE = 0x27;

        public const string CMD_SET_REGION = "30";

        public const string CMD_GET_REGION = "31";

        public const string CMD_SET_RF_CHANNEL = "32";

        public const string CMD_GET_RF_CHANNEL = "33";

        public const string CMD_INSERT_FHSS_CHANNEL = "34";

        public const string CMD_SET_CHN2_CHANNEL = "35";

        public const string CMD_SET_US_CHANNEL = "36";

        public const string CMD_SET_FHSS = "37";

        public const string CMD_OPEN_PA = "3A";

        public const byte CMD_SET_POWER = 0x3B;

        public const string CMD_SET_POWER_STR = "3B";

        public const byte CMD_GET_POWER = 0x3C;

        public const string CMD_GET_POWER_STR = "3C";

        public const string CMD_SET_CW = "3D";

        public const string CMD_ANT = "3F";

        public const string CMD_GET_INV_MODE = "40";

        public const string CMD_SET_INV_MODE = "41";

        public const string CMD_GET_SELECT_PARA = "42";

        public const string CMD_SET_SELECT_PARA = "43";

        public const string CMD_GET_QUERY_PARA = "44";

        public const string CMD_SET_QUERY_PARA = "45";

        public const string CMD_RFM_TAG = "4A";

        public const byte CMD_STOP_MULTI = 0xC0;

        public const string CMD_STOP_MULTI_STR = "C0";

        public const byte CMD_MULTI_ID = 0xC1;

        public const string CMD_MULTI_ID_STR = "C1";

        public const string CMD_WRITE_DATA = "C2";

        public const string CMD_LOCK_UNLOCK = "C3";

        public const string CMD_KILL = "C4";

        public const string CMD_SINGLE_ID = "C8";

        public const byte CMD_INVENTORY = 0xC8;

        public const string CMD_INVENTORY_STR = "C8";

        public const string CMD_READ_DATA = "C9";

        public const string CMD_SENSORTAG_READ = "CA";

        public const string CMD_SENSORTAG_STOP = "CB";

        public const string CMD_NXP_CHANGE_CONFIG = "E0";

        public const string CMD_NXP_READPROTECT = "E1";

        public const string CMD_NXP_RESET_READPROTECT = "E2";

        public const string CMD_NXP_CHANGE_EAS = "E3";

        public const string CMD_NXP_EAS_ALARM = "E4";

        public const string CMD_IPJ_MONZA_QT_READ = "E5";

        public const string CMD_IPJ_MONZA_QT_WRITE = "E6";

        public const byte CMD_EXE_FAILED = 0xFF;

        public const byte FAIL_OK = 0x00;

        public const string FAIL_OK_STR = "00";

        public const string FAIL_INVALID_PARA = "0E";

        public const byte FAIL_INVENTORY_TAG_TIMEOUT = 0x15;

        public const string FAIL_INVENTORY_TAG_TIMEOUT_STR = "15";

        public const string FAIL_INVALID_CMD = "17";

        public const string FAIL_FHSS_FAIL = "20";

        public const string FAIL_ANT_NOT_AVAILABLE = "21";

        public const string FAIL_ACCESS_PWD_ERROR = "16";

        public const string FAIL_READ_MEMORY_NO_TAG = "09";

        public const string FAIL_READ_ERROR_CODE_BASE = "A0";

        public const string FAIL_WRITE_MEMORY_NO_TAG = "10";

        public const string FAIL_WRITE_ERROR_CODE_BASE = "B0";

        public const string FAIL_LOCK_NO_TAG = "13";

        public const string FAIL_LOCK_ERROR_CODE_BASE = "C0";

        public const string FAIL_KILL_NO_TAG = "12";

        public const string FAIL_KILL_ERROR_CODE_BASE = "D0";

        public const string FAIL_NXP_CHANGE_CONFIG_NO_TAG = "1A";

        public const string FAIL_NXP_READPROTECT_NO_TAG = "2A";

        public const string FAIL_NXP_RESET_READPROTECT_NO_TAG = "2B";

        public const string FAIL_NXP_CHANGE_EAS_NO_TAG = "1B";

        public const string FAIL_NXP_CHANGE_EAS_NOT_SECURE = "1C";

        public const string FAIL_NXP_EAS_ALARM_NO_TAG = "1D";

        public const string FAIL_IPJ_MONZA_QT_NO_TAG = "2E";

        public const string FAIL_CUSTOM_CMD_BASE = "E0";

        public const string FAIL_SUBCMD_UNDEF = "F1";

        public const string FAIL_MAINCMD_UNDEF = "F2";

        public const string FAIL_COMMAND_CRC = "F3";

        public const string FAIL_SYS_BUSYING = "F4";

        public const string FAIL_PARAMETER_FAIL = "F5";

        public const string FAIL_READER_FAIL = "F6";

        public const string FAIL_TAG_FAIL = "F7";

        public const string FAIL_UNDEF = "FF";

        public const int ERROR_CODE_OTHER_ERROR = 0;

        public const int ERROR_CODE_MEM_OVERRUN = 3;

        public const int ERROR_CODE_MEM_LOCKED = 4;

        public const int ERROR_CODE_INSUFFICIENT_POWER = 11;

        public const int ERROR_CODE_NON_SPEC_ERROR = 15;

        public const string SUCCESS_MSG_DATA = "00";

        public const string REGION_CODE_CHN2 = "01";

        public const string REGION_CODE_US = "02";

        public const string REGION_CODE_EUR = "03";

        public const string REGION_CODE_CHN1 = "04";

        public const string REGION_CODE_JAPAN = "05";

        public const string REGION_CODE_KOREA = "06";

        public const string SET_ON = "FF";

        public const string SET_OFF = "00";

        public const string INVENTORY_MODE0 = "00";

        public const string INVENTORY_MODE1 = "01";

        public const string INVENTORY_MODE2 = "02";

        public const byte MODULE_HARDWARE_VERSION_FIELD = 0x00;

        public const byte MODULE_SOFTWARE_VERSION_FIELD = 0x01;

        public const byte MODULE_MANUFACTURE_INFO_FIELD = 0x02;

        public const byte MODULE_FIRMWARE_VERSION_SUBCMD = 0x01;

        public const byte READER_FIRMWARE_VERSION_SUBCMD = 0x0A;

        public const byte READER_OPERATION_SET = 0x00;

        public const byte READER_OPERATION_GET = 0x01;

        public const byte READER_DEVICEADDR_BROADCAST = byte.MaxValue;
    }
}