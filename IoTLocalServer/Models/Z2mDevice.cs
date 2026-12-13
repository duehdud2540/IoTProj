using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace IoTLocalServer.Models
{
    //Z2m에서 넘겨주는 json 반환값
    public record Z2mDevice(
        [property: JsonPropertyName("ieee_address")] string IeeeAddress,
        [property: JsonPropertyName("friendly_name")] string FriendlyName,
        [property: JsonPropertyName("type")] string Type,
        [property: JsonPropertyName("model_id")] string? ModelId
    );
}
