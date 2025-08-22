using Newtonsoft.Json;
using WhatsappBusiness.CloudApi.Messages.Response;

namespace OmniApp.UI.Areas.WAMessage.Models
{
	public class TemplateLibrary
	{
		[JsonProperty("name")]
		public string Name { get; set; }

		[JsonProperty("language")]
		public string Language { get; set; }

		[JsonProperty("category")]
		public string Category { get; set; }

		[JsonProperty("subtype")]
		public string Subtype { get; set; }

		[JsonProperty("subtypekey")]
		public string SubtypeKey { get; set; }

		[JsonProperty("id")]
		public long Id { get; set; }

		[JsonProperty("allow_category_change")]
		public bool AllowCategoryChange { get; set; }

		[JsonProperty("status")]
		public string Status { get; set; }

		[JsonProperty("components")]
		public List<Component> Components { get; set; }

		[JsonProperty("media")]
		public string Media { get; set; }
	}
	public class Buttons
	{
		[JsonProperty("type")]
		public string Type { get; set; }

		[JsonProperty("text")]
		public string Text { get; set; }

		[JsonProperty("phone_number")]
		public string PhoneNumber { get; set; }

		[JsonProperty("url")]
		public string Url { get; set; }

		[JsonProperty("otp_type")]
		public string OtpType { get; set; }

		[JsonProperty("example")]
		public List<string> Example { get; set; }

		[JsonProperty("flow_id")]
		public string FlowId { get; set; }
	}

	public class Card
	{
		[JsonProperty("components")]
		public List<Component> Components { get; set; }
	}

	public class Component
	{
		[JsonProperty("type")]
		public string Type { get; set; }

		[JsonProperty("format")]
		public string Format { get; set; }

		[JsonProperty("text")]
		public string Text { get; set; }

		[JsonProperty("example")]
		public Example Example { get; set; }

		[JsonProperty("cards")]
		public List<Card> Cards { get; set; }

		[JsonProperty("buttons")]
		public List<Buttons> Buttons { get; set; }

		[JsonProperty("limited_time_offer")]
		public LimitedTimeOffer LimitedTimeOffer { get; set; }
	}

	public class LimitedTimeOffer
	{
		[JsonProperty("text")]
		public string Text { get; set; }

		[JsonProperty("has_expiration")]
		public bool HasExpiration { get; set; }
	}

	public class Example
	{
		[JsonProperty("header_text")]
		public List<string> HeaderText { get; set; }

		[JsonProperty("body_text")]
		public List<List<string>> BodyText { get; set; }

		[JsonProperty("header_handle")]
		public List<string> HeaderHandle { get; set; }
	}

	public class Paging
	{
		[JsonProperty("cursors")]
		public Cursors Cursors { get; set; }
	}

	public class Cursors
	{
		[JsonProperty("before")]
		public string Before { get; set; }

		[JsonProperty("after")]
		public string After { get; set; }
	}

	public class TemplateLibraryModel 
	{
		[JsonProperty("data")]
		public List<TemplateLibrary> Data { get; set; }

		[JsonProperty("paging")]
		public Paging Paging { get; set; }
	}
}
