entity-effect-guidebook-plant-nutrient =
    { $chance ->
        [1] Adjusts
        *[other] adjust
    } {$nutrient} by [color={$color}]{$amount}[/color]

# nested effects have broken localization, so just set our own localization text.

guidebook-narcolepsy-med-sideffects =
    { $chance ->
      [1] Causes
      *[other] cause
    } jitters and stuttering

guidebook-interval-effect = every { $min } to { $max } seconds
