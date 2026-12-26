## Small and Simple Guidebook Entries for Persistence14

# Polymorph #
entity-effect-guidebook-revert-polymorph = Reverts the target to its original form
entity-effect-guidebook-random-polymorph = Polymorphs the target into a random creature

# Conditions #
entity-condition-has-component =
{ $inverted ->
    [true] the target does not have the { $component } component
    *[false] the target has the { $component } component
}

entity-condition-guidebook-brain-health =
    the brain's health is { $max ->
            [100] at least {NATURALFIXED($min, 2)}%
            *[other] { $min ->
                        [0] at most {NATURALFIXED($max, 2)}%
                        *[other] between {NATURALFIXED($min, 2)}% and {NATURALFIXED($max, 2)}%
                     }
    }


# Factions #
guide-entry-factions = Factions
guide-entry-faction-creation = Faction Creation
guide-entry-faction-modification = Faction Modification

# Persistence #
guide-entry-threshold = Persistence
guide-entry-rumors = Rumors
guide-entry-rumorsrewards = Rumored Imports
guide-entry-insights = Insights/Codex
guide-entry-upgrades = Upgrades
guide-entry-tradestation = Trade Stations/Resonance
guide-entry-making-money = Making Money
guide-entry-threshold-cargo = Persistence Cargo
guide-entry-threshold-mining-hunting = Persistence Mining/Hunting
guide-entry-threshold-gas-mining = Persistence Gas Mining
guide-entry-threshold-science = Persistence Science
guide-entry-death = Death
guide-entry-achievements = Achievements
guide-entry-grid-control = Grid Control
guide-entry-access-control = Access Control
guide-entry-threshold-medical = Persistence Medical
guide-entry-threshold-botany = Persistence Botany
guide-entry-threshold-engineering = Persistence Engineering
guide-entry-character-background = Character Background
guide-entry-message-boards = Message Boards
# Persistence Medical #
guide-entry-threshold-medicine-metabolism = Medicine & Metabolism
guide-entry-threshold-topicals = Topicals
guide-entry-threshold-resuscitation = Resuscitation

# Writing #

guide-entry-text-colors = Text Colors

# Botany #

guide-entry-plant-nutrients = Plant nutrients
