namespace HwidChanger;

public class ChangeOptions
{
	public bool MachineGuid = true;

	public bool HwProfile = true;

	public bool ProductId = true;

	public bool Sqm = true;

	public bool SusClient = true;

	public bool ComputerName = true;

	public bool Macs = true;

	public bool Volumes = true;

	public bool DiskIds;

	public bool RestartNet = true;

	public bool All
	{
		get
		{
			if (MachineGuid && HwProfile && ProductId && Sqm && SusClient && ComputerName && Macs)
			{
				return Volumes;
			}
			return false;
		}
	}

	public bool Any
	{
		get
		{
			if (!MachineGuid && !HwProfile && !ProductId && !Sqm && !SusClient && !ComputerName && !Macs && !Volumes)
			{
				return DiskIds;
			}
			return true;
		}
	}

	public void SetAll(bool v)
	{
		MachineGuid = (HwProfile = (ProductId = (Sqm = (SusClient = (ComputerName = (Macs = (Volumes = v)))))));
		RestartNet = v;
	}
}
