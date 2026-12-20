using System.Collections.Generic;

namespace HwidChanger;

public class HwidState
{
	public int version = 2;

	public string captured_at;

	public string machine_guid;

	public string hw_profile_guid;

	public string product_id;

	public string sqm_machine_id;

	public string sus_client_id;

	public string sus_client_id_validation_b64;

	public string computer_name;

	public string active_computer_name;

	public string tcpip_hostname;

	public string tcpip_nv_hostname;

	public Dictionary<string, MacInfo> macs = new Dictionary<string, MacInfo>();

	public Dictionary<string, string> volumes = new Dictionary<string, string>();

	public Dictionary<string, DiskIdInfo> disk_ids = new Dictionary<string, DiskIdInfo>();
}
