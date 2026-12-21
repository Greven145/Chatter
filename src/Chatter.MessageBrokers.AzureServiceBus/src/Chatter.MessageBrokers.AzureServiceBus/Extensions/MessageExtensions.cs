using Azure.Messaging.ServiceBus;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;

namespace Chatter.MessageBrokers.AzureServiceBus.Extensions
{
    public static class MessageExtensions
    {
        public static ServiceBusMessage WithHashedBodyMessageId(this ServiceBusMessage message, string messageId)
        {
            if (!string.IsNullOrWhiteSpace(messageId))
            {
                message.MessageId = messageId;
                return message;
            }

            message.MessageId = Convert.ToHexString(SHA256.HashData(message.Body.ToMemory().Span));
            return message;
        }

        public static ServiceBusMessage WithApplicationProperties(this ServiceBusMessage message, IDictionary<string, object> applicationProperties)
        {
            foreach (var kvp in applicationProperties)
            {
                message.ApplicationProperties[kvp.Key] = kvp.Value;
            }
            return message;
        }

        public static ServiceBusMessage AddApplicationProperty(this ServiceBusMessage message, string name, object value)
        {
            message.ApplicationProperties[name] = value;
            return message;
        }
    }
}
