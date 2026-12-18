using Tests;

ActivationPaintTests.Run();
SensorTests.Run();
CreatureSensorTests.Run();
LightningRodTests.Run();
GhostTests.Run();
LodebreakerTests.Run();
TileCircleTests.Run();

if (TestRunner.Failures > 0)
{
    Console.Error.WriteLine($"{TestRunner.Failures} test(s) failed");
    return 1;
}
Console.WriteLine("all tests passed");
return 0;
