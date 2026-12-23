global using UsedImplicitlyAttribute = EFT.Trainer.TrainerUsedImplicitlyAttribute;

using System;
using System.Diagnostics;

namespace EFT.Trainer;

[Conditional("JETBRAINS_ANNOTATIONS")]
internal sealed class TrainerUsedImplicitlyAttribute : Attribute;
