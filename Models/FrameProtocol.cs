using System;

namespace MarkingBridge.Models
{
    public class FrameProtocol
    {
        public int FrameLength => 8;

        public byte FrameHeader { get; }
        public byte FrameTail { get; }

        private readonly byte _pcCode;
        private readonly byte _mcuCode;
        private readonly byte _sigOk;
        private readonly byte _sigNg;
        private readonly byte _sigStart;
        private readonly byte _sigNone;
        private readonly byte _reserved4;
        private readonly byte _reserved5;

        public byte PcCode => _pcCode;
        public byte McuCode => _mcuCode;
        public byte SigOk => _sigOk;
        public byte SigNg => _sigNg;
        public byte SigStart => _sigStart;
        public byte SigNone => _sigNone;

        public FrameProtocol(SerialConfig cfg)
        {
            FrameHeader = HexToByte(cfg.FrameHeaderHex, "帧头");
            FrameTail = HexToByte(cfg.FrameTailHex, "帧尾");
            _pcCode = HexToByte(cfg.PcCode, "上位机代号");
            _mcuCode = HexToByte(cfg.McuCode, "单片机代号");
            _sigOk = HexToByte(cfg.OkSig, "OK信号");
            _sigNg = HexToByte(cfg.NgSig, "NG信号");
            _sigStart = HexToByte(cfg.StartSig, "START信号");
            _sigNone = HexToByte(cfg.NoneSig, "无信号占位");
            _reserved4 = HexToByte(cfg.ReservedByte4, "预留字节4");
            _reserved5 = HexToByte(cfg.ReservedByte5, "预留字节5");
        }

        private static byte HexToByte(string hex, string fieldName)
        {
            if (string.IsNullOrWhiteSpace(hex))
                throw new ArgumentException($"{fieldName} 配置值为空");
            try
            {
                return Convert.ToByte(hex.Trim(), 16);
            }
            catch
            {
                throw new ArgumentException($"{fieldName} 配置值 '{hex}' 无效，需为十六进制(00-FF)");
            }
        }

        public byte CalcChecksum(byte[] data)
        {
            if (data.Length < 6) return 0;
            int sum = 0;
            for (int i = 1; i <= 5; i++)
                sum += data[i];
            return (byte)(sum & 0xFF);
        }

        public byte[] BuildPcToMcuFrame(byte sig2, byte sig3)
        {
            var frame = new byte[FrameLength];
            frame[0] = FrameHeader;
            frame[1] = _mcuCode;
            frame[2] = sig2;
            frame[3] = sig3;
            frame[4] = _reserved4;
            frame[5] = _reserved5;
            frame[6] = CalcChecksum(frame);
            frame[7] = FrameTail;
            return frame;
        }

        public (bool valid, string? cmdType, string? reason) VerifyFrame(byte[] frame)
        {
            if (frame.Length < FrameLength)
                return (false, null, "长度不足");
            if (frame[0] != FrameHeader)
                return (false, null, "帧头错误");
            if (frame[7] != FrameTail)
                return (false, null, "帧尾错误");
            if (CalcChecksum(frame) != frame[6])
                return (false, null, "校验和错误");

            if (frame[3] == _sigStart)
                return (true, "START", null);
            if (frame[2] == _sigOk)
                return (true, "OK", null);
            if (frame[2] == _sigNg)
                return (true, "NG", null);
            return (false, null, "未知信号");
        }

        public static string FrameToHex(byte[] frame)
        {
            return BitConverter.ToString(frame).Replace('-', ' ');
        }

        public string Describe()
        {
            return $"帧格式: {FrameHeader:X2} XX XX XX {_reserved4:X2} {_reserved5:X2} 校验 {FrameTail:X2}";
        }
    }
}
