using System;
using System.Security.Cryptography;

namespace Chatter.MessageBrokers.Sending
{
    public class HashedBodyGuidGenerator : IMessageIdGenerator
    {
        public Guid GenerateId(byte[] seedData = null)
        {
            if (seedData is null)
            {
                return Guid.NewGuid();
            }

            Span<byte> hash = stackalloc byte[32];
            SHA256.HashData(seedData, hash);
            return new Guid(hash[..16]);
        }
    }
}
