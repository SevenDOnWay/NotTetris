using UnityEngine;
using VContainer;
using VContainer.Unity;

public class GameLifeTimeScope : LifetimeScope {
    protected override void Configure(IContainerBuilder builder) {
            builder.Register<PlayScreen>(Lifetime.Singleton)
                    .WithParameter("cam", Camera.main)
                    .WithParameter("padding", 0.8f)
                    .WithParameter("cols", 10)
                    .WithParameter("rows", 27);

        builder.RegisterComponentInHierarchy<GridManager>();
        builder.RegisterComponentInHierarchy<BlockFactory>();
        builder.RegisterComponentInHierarchy<SpawnManager>();
        builder.RegisterComponentInHierarchy<PlayerShooter>();
    }

}
