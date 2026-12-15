using InduLink.Exceptions;
using InduLink.Protocols.S7;
using NUnit.Framework;

namespace InduLink.Tests
{
    [TestFixture]
    public sealed class S7WriteValueEncoderTests
    {
        [Test]
        public void EncodeNativeStringOnlyAtByteBoundary()
        {
            const byte CAPACITY = 3;
            const string ADDRESS = "DB1.DBX4.0";
            var parser = new S7AddressParser();
            var request = new InduLink.Abstractions.WriteRequest(
                "plc", ADDRESS, InduLink.Abstractions.DataType.S7String, "A", CAPACITY);
            var bytes = SiemensS7Client.EncodeWriteBytes(parser.ParseTyped(ADDRESS), request);
            Assert.That(bytes, Is.EqualTo(new byte[] { CAPACITY, 1, (byte)'A', 0, 0 }));

            var misaligned = parser.ParseTyped("DB1.DBX4.1");
            Assert.Throws<InduLinkAddressParseException>(() =>
                SiemensS7Client.EncodeWriteBytes(misaligned, request));
        }

        [Test]
        public void Options_DefaultToNoAutomaticWriteReplay()
        {
            Assert.IsFalse(new SiemensS7ClientOptions().AutoReconnectWrites);
        }

        [Test]
        public void EncodeString_PadsToConfiguredLength()
        {
            var encoded = S7WriteValueEncoder.EncodeString("AB", 4);

            CollectionAssert.AreEqual(new byte[] { 65, 66, 0, 0 }, encoded);
        }

        [Test]
        public void EncodeString_RejectsPayloadLongerThanConfiguredLength()
        {
            Assert.Throws<InduLinkDataConversionException>(
                () => S7WriteValueEncoder.EncodeString("ABC", 2));
        }

        [Test]
        public void EncodeS7String_WritesHeaderAndCharacters()
        {
            var encoded = S7WriteValueEncoder.EncodeS7String("AB", 4);

            CollectionAssert.AreEqual(new byte[] { 4, 2, 65, 66, 0, 0 }, encoded);
        }

        [Test]
        public void EncodeByteArray_PadsToConfiguredLength()
        {
            var encoded = S7WriteValueEncoder.EncodeByteArray(new byte[] { 1, 2 }, 4);

            CollectionAssert.AreEqual(new byte[] { 1, 2, 0, 0 }, encoded);
        }

        [Test]
        public void EncodeByteArray_RejectsZeroLength()
        {
            Assert.Throws<InduLinkDataConversionException>(
                () => S7WriteValueEncoder.EncodeByteArray(new byte[0], 0));
        }
    }
}
