using System;
using Microsoft.Win32;

namespace HwidChanger;

internal static class Eula
{
	public const string VERSION = "2026-05-17";

	private const string REG_PATH = "Software\\HwidChanger";

	private const string BodyRu = "Перед сменой HWID необходимо принять условия Лицензионного соглашения.\r\n\r\n1. НАЗНАЧЕНИЕ\r\nHwidChanger предназначен для управления аппаратными идентификаторами вашего собственного устройства в целях конфиденциальности и приватности.\r\n\r\n2. ОТВЕТСТВЕННОСТЬ ПОЛЬЗОВАТЕЛЯ\r\nВы обязуетесь использовать ПО только в законных целях. Вы самостоятельно отвечаете за соблюдение правил и пользовательских соглашений любых сторонних сервисов и платформ. Использование ПО для нарушения их правил осуществляется на ваш собственный риск.\r\n\r\n3. ОТКАЗ ОТ ГАРАНТИЙ\r\nПО предоставляется «как есть», без гарантий бесперебойной работы и отсутствия ошибок.\r\n\r\n4. ОГРАНИЧЕНИЕ ОТВЕТСТВЕННОСТИ\r\nПравообладатель не несёт ответственности за сбои операционной системы, драйверов, активации Windows, прикладного ПО и оборудования, вызванные сменой HWID, за потерю данных, а также за блокировки и санкции со стороны сторонних сервисов.\r\n\r\n5. РЕЗЕРВНОЕ КОПИРОВАНИЕ\r\nСмена HWID может быть необратимой. Позаботьтесь о резервной копии важных данных заранее.\r\n\r\nПолный текст соглашения доступен на сайте hwidchange.com.";

	private const string BodyEn = "You must accept the License Agreement before changing HWID.\r\n\r\n1. PURPOSE\r\nHwidChanger is intended for managing the hardware identifiers of your own device for the purposes of confidentiality and privacy.\r\n\r\n2. USER RESPONSIBILITY\r\nYou undertake to use the software solely for lawful purposes. You are solely responsible for complying with the rules and user agreements of any third-party services and platforms. Using the software to violate their rules is done at your own risk.\r\n\r\n3. DISCLAIMER OF WARRANTIES\r\nThe software is provided \"as is\", without warranties of uninterrupted operation or absence of errors.\r\n\r\n4. LIMITATION OF LIABILITY\r\nThe Licensor is not liable for failures of the operating system, drivers, Windows activation, application software and hardware caused by changing HWID, for loss of data, or for bans and sanctions imposed by third-party services.\r\n\r\n5. BACKUP\r\nAn HWID change may be irreversible. Back up important data in advance.\r\n\r\nThe full agreement is available at hwidchange.com.";

	public static bool Accepted
	{
		get
		{
			try
			{
				using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\HwidChanger");
				if (registryKey == null)
				{
					return false;
				}
				return registryKey.GetValue("EulaAccepted") as string == "2026-05-17";
			}
			catch
			{
				return false;
			}
		}
	}

	public static string Url => "***REDACTED***" + L.Lang + "/terms";

	public static string Body
	{
		get
		{
			if (!(L.Lang == "ru"))
			{
				return "You must accept the License Agreement before changing HWID.\r\n\r\n1. PURPOSE\r\nHwidChanger is intended for managing the hardware identifiers of your own device for the purposes of confidentiality and privacy.\r\n\r\n2. USER RESPONSIBILITY\r\nYou undertake to use the software solely for lawful purposes. You are solely responsible for complying with the rules and user agreements of any third-party services and platforms. Using the software to violate their rules is done at your own risk.\r\n\r\n3. DISCLAIMER OF WARRANTIES\r\nThe software is provided \"as is\", without warranties of uninterrupted operation or absence of errors.\r\n\r\n4. LIMITATION OF LIABILITY\r\nThe Licensor is not liable for failures of the operating system, drivers, Windows activation, application software and hardware caused by changing HWID, for loss of data, or for bans and sanctions imposed by third-party services.\r\n\r\n5. BACKUP\r\nAn HWID change may be irreversible. Back up important data in advance.\r\n\r\nThe full agreement is available at hwidchange.com.";
			}
			return "Перед сменой HWID необходимо принять условия Лицензионного соглашения.\r\n\r\n1. НАЗНАЧЕНИЕ\r\nHwidChanger предназначен для управления аппаратными идентификаторами вашего собственного устройства в целях конфиденциальности и приватности.\r\n\r\n2. ОТВЕТСТВЕННОСТЬ ПОЛЬЗОВАТЕЛЯ\r\nВы обязуетесь использовать ПО только в законных целях. Вы самостоятельно отвечаете за соблюдение правил и пользовательских соглашений любых сторонних сервисов и платформ. Использование ПО для нарушения их правил осуществляется на ваш собственный риск.\r\n\r\n3. ОТКАЗ ОТ ГАРАНТИЙ\r\nПО предоставляется «как есть», без гарантий бесперебойной работы и отсутствия ошибок.\r\n\r\n4. ОГРАНИЧЕНИЕ ОТВЕТСТВЕННОСТИ\r\nПравообладатель не несёт ответственности за сбои операционной системы, драйверов, активации Windows, прикладного ПО и оборудования, вызванные сменой HWID, за потерю данных, а также за блокировки и санкции со стороны сторонних сервисов.\r\n\r\n5. РЕЗЕРВНОЕ КОПИРОВАНИЕ\r\nСмена HWID может быть необратимой. Позаботьтесь о резервной копии важных данных заранее.\r\n\r\nПолный текст соглашения доступен на сайте hwidchange.com.";
		}
	}

	public static void Accept()
	{
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\HwidChanger");
			if (registryKey != null)
			{
				registryKey.SetValue("EulaAccepted", "2026-05-17", RegistryValueKind.String);
				registryKey.SetValue("EulaAcceptedAt", DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'"), RegistryValueKind.String);
			}
		}
		catch
		{
		}
	}
}
