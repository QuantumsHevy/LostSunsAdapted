using System;
using CrunchDrives.Core;
using Xunit;
public class CrunchMathTests
{
    [Fact]
    public void Duna_half_trip_at_1c_is_about_17_seconds()
        => Assert.InRange(CrunchMath.SecondsForDistance(5e9, 1.0), 16, 18);
    [Fact]
    public void Fast_segment_hits_sphere_between_ticks()
    {
        var hit = CrunchMath.SweepEntry(new Vec3d(-1e7, 0, 0), new Vec3d(1e7, 0, 0), new Vec3d(0, 0, 0), 1e6);
        Assert.NotNull(hit);
        Assert.InRange(hit.Value, 0.44, 0.46);
    }
    [Fact]
    public void Segment_missing_sphere_returns_null()
        => Assert.Null(CrunchMath.SweepEntry(new Vec3d(-1e7, 5e6, 0), new Vec3d(1e7, 5e6, 0), new Vec3d(0, 0, 0), 1e6));
    static double TrapezoidTotal(double averageC, double duration, double ramp, out bool allNonNegative)
    {
        const double dt = 0.02;
        double t = 0, total = 0;
        allNonNegative = true;
        while (t < duration - 1e-12)
        {
            double step = Math.Min(dt, duration - t);
            double d = CrunchMath.TrapezoidDisplacementPerTick(averageC, t, step, duration, ramp);
            if (d < -1e-6) allNonNegative = false;
            total += d;
            t += step;
        }
        return total;
    }
    [Theory]
    [InlineData(0.001)]
    [InlineData(0.05)]
    [InlineData(0.1)]
    [InlineData(0.25)]
    public void Trapezoid_covers_same_total_distance_as_constant_speed(double ramp)
    {
        double expected = 225.0 * CrunchMath.C * 100.0;
        double total = TrapezoidTotal(225.0, 100.0, ramp, out bool nonNegative);
        Assert.InRange(total / expected, 0.999999, 1.000001);
        Assert.True(nonNegative);
    }
    [Fact]
    public void Trapezoid_starts_and_ends_at_rest()
    {
        Assert.Equal(0.0, CrunchMath.TrapezoidSpeedFactor(0.0, 0.1), 9);
        Assert.Equal(0.0, CrunchMath.TrapezoidSpeedFactor(1.0, 0.1), 9);
    }
    [Fact]
    public void Trapezoid_cruise_speed_is_the_peak()
        => Assert.Equal(1.0 / 0.9, CrunchMath.TrapezoidSpeedFactor(0.5, 0.1), 9);
    [Fact]
    public void Trapezoid_peak_factor_matches_cruise_speed()
        => Assert.Equal(CrunchMath.TrapezoidPeakFactor(0.1), CrunchMath.TrapezoidSpeedFactor(0.5, 0.1), 9);
    [Fact]
    public void Trapezoid_ramps_rise_and_fall_smoothly()
    {
        double previous = 0.0;
        for (int i = 0; i <= 100; i++)
        {
            double f = CrunchMath.TrapezoidSpeedFactor(i / 1000.0, 0.1);
            Assert.True(f >= previous - 1e-9);
            previous = f;
        }
        previous = CrunchMath.TrapezoidSpeedFactor(0.9, 0.1);
        for (int i = 1; i <= 100; i++)
        {
            double f = CrunchMath.TrapezoidSpeedFactor(0.9 + i / 1000.0, 0.1);
            Assert.True(f <= previous + 1e-9);
            previous = f;
        }
    }
    [Fact]
    public void Trapezoid_spends_most_of_the_crunch_near_peak_speed()
    {
        double peak = CrunchMath.TrapezoidPeakFactor(0.1);
        int near = 0;
        for (int i = 0; i < 1000; i++)
            if (CrunchMath.TrapezoidSpeedFactor((i + 0.5) / 1000.0, 0.1) >= 0.99 * peak) near++;
        Assert.True(near >= 800);
    }
    [Fact]
    public void Trapezoid_speed_factor_matches_per_tick_displacement()
    {
        double ramp = 0.1, duration = 10.0, dt = 0.001, t = 0.5;
        double perTick = CrunchMath.TrapezoidDisplacementPerTick(1.0, t, dt, duration, ramp);
        double factor = perTick / (CrunchMath.C * dt);
        double expected = CrunchMath.TrapezoidSpeedFactor((t + dt / 2) / duration, ramp);
        Assert.InRange(factor / expected, 0.999, 1.001);
    }
    [Fact]
    public void Trapezoid_displacement_is_zero_after_the_duration()
        => Assert.Equal(0.0, CrunchMath.TrapezoidDisplacementPerTick(225.0, 10.0, 0.02, 10.0, 0.1), 6);
    [Fact]
    public void A_ramp_is_the_ramp_seconds_share_of_the_leg_but_never_more_than_half()
    {
        Assert.Equal(0.05, CrunchMath.RampFraction(100.0, 5.0), 9);
        Assert.Equal(0.5, CrunchMath.RampFraction(4.0, 5.0), 9);
    }
    [Fact]
    public void A_very_long_leg_averages_almost_its_peak_speed()
        => Assert.InRange(CrunchMath.MaxAverageForPeak(250.0, 3.8e16, 0.0, 5.0), 249.99, 250.0);
    [Fact]
    public void A_short_leg_averages_half_its_peak_speed()
        => Assert.Equal(125.0, CrunchMath.MaxAverageForPeak(250.0, 2.5e10, 0.0, 5.0), 9);
    [Theory]
    [InlineData(2.5e10)]
    [InlineData(3e11)]
    [InlineData(1e12)]
    [InlineData(1e13)]
    [InlineData(3.8e16)]
    public void The_peak_of_a_capped_leg_is_exactly_the_peak_cap(double meters)
    {
        double average = CrunchMath.MaxAverageForPeak(250.0, meters, 0.0, 5.0);
        double duration = CrunchMath.SecondsForDistance(meters, average);
        double ramp = CrunchMath.RampFraction(duration, 5.0);
        Assert.InRange(average * CrunchMath.TrapezoidPeakFactor(ramp), 249.999, 250.001);
    }
    [Fact]
    public void A_fixed_time_leg_uses_its_own_ramp_share()
    {
        Assert.Equal(237.5, CrunchMath.MaxAverageForPeak(250.0, 0.0, 100.0, 5.0), 9);
        Assert.Equal(125.0, CrunchMath.MaxAverageForPeak(250.0, 0.0, 4.0, 5.0), 9);
    }
    const double MinC = 2.5;
    const double MaxC = 250.0;
    const double MinSpool = 5.0;
    const double FullSpool = 1800.0;
    static double Coef(double seconds) => CrunchMath.SpoolCoefficient(seconds, MinC, MaxC, MinSpool, FullSpool);
    [Fact]
    public void A_spool_no_longer_than_the_minimum_gives_the_slowest_speed()
    {
        Assert.Equal(2.5, Coef(0.0), 9);
        Assert.Equal(2.5, Coef(5.0), 9);
    }
    [Fact]
    public void A_full_spool_gives_the_top_speed_and_a_longer_one_does_not_add_to_it()
    {
        Assert.Equal(250.0, Coef(1800.0), 9);
        Assert.Equal(250.0, Coef(5000.0), 9);
    }
    [Fact]
    public void The_coefficient_rises_in_a_straight_line_with_the_spool()
    {
        Assert.InRange(Coef(300.0), 43.1, 43.3);
        Assert.InRange(Coef(168.2), 24.9, 25.1);
        Assert.Equal(0.5 * (MinC + MaxC), Coef(902.5), 6);
    }
    [Fact]
    public void A_longer_spool_never_gives_a_slower_speed()
    {
        double previous = 0.0;
        for (int i = 0; i <= 400; i++)
        {
            double c = Coef(i * 5.0);
            Assert.True(c >= previous - 1e-12);
            previous = c;
        }
    }
    [Fact]
    public void A_spool_with_no_room_to_rise_steps_from_the_minimum_to_the_maximum()
    {
        Assert.Equal(2.5, CrunchMath.SpoolCoefficient(4.0, MinC, MaxC, 5.0, 5.0), 9);
        Assert.Equal(250.0, CrunchMath.SpoolCoefficient(6.0, MinC, MaxC, 5.0, 5.0), 9);
    }
    [Fact]
    public void A_leg_can_use_the_whole_spool_when_it_is_long_and_not_too_close()
        => Assert.Equal(100.0, CrunchMath.LegSpeed(100.0, 250.0, 5.0, 1e13, 0.0, 0.1), 9);
    [Fact]
    public void A_short_leg_is_held_to_half_the_peak_speed()
        => Assert.Equal(125.0, CrunchMath.LegSpeed(250.0, 250.0, 5.0, 2.5e10, 0.0, 0.1), 9);
    [Fact]
    public void A_target_closer_than_the_shortest_leg_lowers_the_speed()
    {
        double c = CrunchMath.LegSpeed(250.0, 250.0, 5.0, 1e9, 0.0, 0.1);
        Assert.InRange(c, 33.3, 33.4);
        Assert.InRange(CrunchMath.SecondsForDistance(1e9, c), 0.0999, 0.1001);
    }
    [Fact]
    public void A_fixed_time_leg_ignores_the_shortest_leg_rule()
        => Assert.Equal(237.5, CrunchMath.LegSpeed(250.0, 250.0, 5.0, 0.0, 100.0, 0.1), 9);
    [Fact]
    public void The_tube_is_dark_at_rest()
    {
        Assert.Equal(0.0, CrunchMath.SpeedIntensity(0.0, 1.0), 9);
        Assert.Equal(0.0, CrunchMath.SpeedIntensity(-3.0, 1.0), 9);
        Assert.Equal(0.0, CrunchMath.SpeedIntensity(double.NaN, 1.0), 9);
    }
    [Fact]
    public void The_tube_brightens_in_a_straight_line_up_to_full_at_1c()
    {
        Assert.Equal(0.25, CrunchMath.SpeedIntensity(0.25, 1.0), 9);
        Assert.Equal(0.5, CrunchMath.SpeedIntensity(0.5, 1.0), 9);
        Assert.Equal(1.0, CrunchMath.SpeedIntensity(1.0, 1.0), 9);
    }
    [Fact]
    public void The_tube_stays_at_full_brightness_above_1c()
    {
        Assert.Equal(1.0, CrunchMath.SpeedIntensity(1.5, 1.0), 9);
        Assert.Equal(1.0, CrunchMath.SpeedIntensity(250.0, 1.0), 9);
    }
    [Fact]
    public void The_tube_reaches_full_brightness_at_the_speed_it_is_given()
    {
        Assert.Equal(0.5, CrunchMath.SpeedIntensity(2.0, 4.0), 9);
        Assert.Equal(1.0, CrunchMath.SpeedIntensity(4.0, 4.0), 9);
    }
    [Fact]
    public void Any_movement_is_full_brightness_when_no_full_speed_is_set()
    {
        Assert.Equal(1.0, CrunchMath.SpeedIntensity(0.01, 0.0), 9);
        Assert.Equal(0.0, CrunchMath.SpeedIntensity(0.0, 0.0), 9);
    }
    [Fact]
    public void A_faster_crunch_is_never_dimmer()
    {
        double previous = 0.0;
        for (int i = 0; i <= 400; i++)
        {
            double b = CrunchMath.SpeedIntensity(i * 0.01, 1.0);
            Assert.True(b >= previous - 1e-12);
            previous = b;
        }
    }
    [Fact]
    public void The_field_is_at_the_lowest_pitch_at_rest_and_the_highest_at_the_drives_top_speed()
    {
        Assert.Equal(0.0, CrunchMath.SpeedPitchFraction(0.0, 250.0), 9);
        Assert.Equal(1.0, CrunchMath.SpeedPitchFraction(250.0, 250.0), 9);
        Assert.Equal(1.0, CrunchMath.SpeedPitchFraction(900.0, 250.0), 9);
    }
    [Fact]
    public void Sublight_speeds_are_audible_in_the_pitch_of_a_250c_drive()
        => Assert.InRange(CrunchMath.SpeedPitchFraction(1.0, 250.0), 0.12, 0.13);
    [Fact]
    public void The_same_speed_is_higher_pitched_on_a_slower_drive()
        => Assert.True(CrunchMath.SpeedPitchFraction(1.0, 2.5) > CrunchMath.SpeedPitchFraction(1.0, 250.0));
    [Fact]
    public void A_faster_crunch_is_never_lower_pitched()
    {
        double previous = 0.0;
        for (int i = 0; i <= 500; i++)
        {
            double f = CrunchMath.SpeedPitchFraction(i * 0.5, 250.0);
            Assert.True(f >= previous - 1e-12);
            previous = f;
        }
    }
    [Fact]
    public void A_drive_with_no_top_speed_has_no_pitch_change()
        => Assert.Equal(0.0, CrunchMath.SpeedPitchFraction(5.0, 0.0), 9);
    [Fact]
    public void A_full_curve_is_the_ellipse()
    {
        Assert.Equal(1.0, CrunchMath.TubeRadiusScale(0.0, 1.0), 9);
        Assert.Equal(0.8, CrunchMath.TubeRadiusScale(0.6, 1.0), 9);
        Assert.Equal(0.0, CrunchMath.TubeRadiusScale(1.0, 1.0), 9);
    }
    [Fact]
    public void No_curve_is_a_straight_tube()
    {
        for (int i = 0; i <= 10; i++)
            Assert.Equal(1.0, CrunchMath.TubeRadiusScale(i / 10.0, 0.0), 9);
    }
    [Fact]
    public void A_half_curve_is_halfway_between_straight_and_the_ellipse()
    {
        Assert.Equal(0.9, CrunchMath.TubeRadiusScale(0.6, 0.5), 9);
        Assert.Equal(0.5, CrunchMath.TubeRadiusScale(1.0, 0.5), 9);
    }
    [Fact]
    public void A_straighter_tube_is_never_narrower()
    {
        for (int i = 0; i <= 10; i++)
        {
            double u = i / 10.0;
            Assert.True(CrunchMath.TubeRadiusScale(u, 0.25) >= CrunchMath.TubeRadiusScale(u, 0.75) - 1e-12);
        }
    }
    [Fact]
    public void The_tube_is_opaque_up_to_the_solid_distance_and_fades_to_nothing_at_its_end()
    {
        Assert.Equal(1.0, CrunchMath.TubeEndAlpha(0.0, 6.0, 10.0), 9);
        Assert.Equal(1.0, CrunchMath.TubeEndAlpha(6.0, 6.0, 10.0), 9);
        Assert.Equal(0.5, CrunchMath.TubeEndAlpha(8.0, 6.0, 10.0), 9);
        Assert.Equal(0.0, CrunchMath.TubeEndAlpha(10.0, 6.0, 10.0), 9);
    }
    [Fact]
    public void A_solid_distance_at_the_end_leaves_the_tube_opaque_all_the_way()
    {
        Assert.Equal(1.0, CrunchMath.TubeEndAlpha(9.99, 10.0, 10.0), 9);
        Assert.Equal(1.0, CrunchMath.TubeEndAlpha(10.0, 10.0, 10.0), 9);
    }
    [Fact]
    public void The_fade_starts_at_the_ring_the_craft_s_reach_or_never()
    {
        Assert.Equal(0.0, CrunchMath.TubeSolidDistance(6.0, 10.0, 0.0), 9);
        Assert.Equal(3.0, CrunchMath.TubeSolidDistance(6.0, 10.0, 0.5), 9);
        Assert.Equal(6.0, CrunchMath.TubeSolidDistance(6.0, 10.0, 1.0), 9);
        Assert.Equal(8.0, CrunchMath.TubeSolidDistance(6.0, 10.0, 1.5), 9);
        Assert.Equal(10.0, CrunchMath.TubeSolidDistance(6.0, 10.0, 2.0), 9);
    }
    [Fact]
    public void The_fade_start_setting_is_kept_between_0_and_2()
    {
        Assert.Equal(0.0, CrunchMath.TubeSolidDistance(6.0, 10.0, -1.0), 9);
        Assert.Equal(10.0, CrunchMath.TubeSolidDistance(6.0, 10.0, 5.0), 9);
    }
    [Fact]
    public void A_craft_reaching_the_tip_still_leaves_the_tip_to_fade_at_a_setting_of_1()
        => Assert.Equal(9.5, CrunchMath.TubeSolidDistance(12.0, 10.0, 1.0), 9);
    [Fact]
    public void The_fade_start_never_moves_the_solid_distance_closer_to_the_ring_as_it_rises()
    {
        double previous = 0.0;
        for (int i = 0; i <= 40; i++)
        {
            double d = CrunchMath.TubeSolidDistance(6.0, 10.0, i * 0.05);
            Assert.True(d >= previous - 1e-12);
            previous = d;
        }
    }
    [Fact]
    public void With_a_full_curve_the_tube_length_fits_the_ellipse()
    {
        double length = CrunchMath.TubeRequiredLength(10.0, 0.6, 1.0, 1.75, 1.0, out bool capped);
        Assert.Equal(10.0 / 0.8 * 1.05, length, 9);
        Assert.False(capped);
    }
    [Fact]
    public void With_no_curve_a_part_inside_the_radius_needs_no_extra_length()
    {
        double length = CrunchMath.TubeRequiredLength(10.0, 0.9, 1.0, 1.75, 0.0, out bool capped);
        Assert.Equal(10.0 * 1.05, length, 9);
        Assert.False(capped);
    }
    [Fact]
    public void A_straighter_tube_never_needs_to_be_longer()
    {
        double previous = double.MaxValue;
        for (int i = 0; i <= 20; i++)
        {
            double length = CrunchMath.TubeRequiredLength(10.0, 0.9, 1.0, 100.0, 1.0 - i * 0.05, out bool _);
            Assert.True(length <= previous + 1e-9);
            previous = length;
        }
    }
    [Fact]
    public void A_straighter_tube_needs_less_length_for_a_wide_part()
    {
        double bubble = CrunchMath.TubeRequiredLength(10.0, 0.9, 1.0, 100.0, 1.0, out bool _);
        double half = CrunchMath.TubeRequiredLength(10.0, 0.9, 1.0, 100.0, 0.5, out bool _);
        Assert.True(half < bubble);
    }
    [Fact]
    public void A_part_far_too_wide_for_the_tube_is_capped_and_left_poking_out()
    {
        double length = CrunchMath.TubeRequiredLength(10.0, 5.0, 1.0, 1.75, 1.0, out bool capped);
        Assert.Equal(17.5, length, 9);
        Assert.True(capped);
    }
    [Fact]
    public void A_part_behind_the_ring_needs_no_length()
        => Assert.Equal(0.0, CrunchMath.TubeRequiredLength(-3.0, 0.5, 1.0, 1.75, 1.0, out bool _), 9);
    [Fact]
    public void A_craft_inside_a_zone_heading_outward_moves_away_from_its_centre()
        => Assert.True(CrunchMath.MovesAwayFrom(new Vec3d(5e5, 0, 0), new Vec3d(1, 0, 0), new Vec3d(0, 0, 0)));
    [Fact]
    public void A_craft_inside_a_zone_heading_inward_does_not()
        => Assert.False(CrunchMath.MovesAwayFrom(new Vec3d(5e5, 0, 0), new Vec3d(-1, 0, 0), new Vec3d(0, 0, 0)));
    [Fact]
    public void A_craft_heading_sideways_counts_as_moving_away()
        => Assert.True(CrunchMath.MovesAwayFrom(new Vec3d(5e5, 0, 0), new Vec3d(0, 1, 0), new Vec3d(0, 0, 0)));
    [Fact]
    public void A_path_that_leaves_a_zone_it_started_in_never_comes_back_in()
    {
        var center = new Vec3d(0, 0, 0);
        var heading = new Vec3d(0.6, 0.8, 0);
        var start = new Vec3d(3e5, 4e5 * 0.5, 0);
        Assert.True(CrunchMath.MovesAwayFrom(start, heading, center));
        Assert.Equal(0.0, CrunchMath.SweepEntry(start, start + heading * 1e5, center, 1e6));
        var outside = start + heading * 2e6;
        Assert.Null(CrunchMath.SweepEntry(outside, outside + heading * 1e9, center, 1e6));
    }
    [Fact]
    public void A_path_heading_deeper_into_a_zone_is_a_hit_at_once()
    {
        var center = new Vec3d(0, 0, 0);
        var start = new Vec3d(5e5, 0, 0);
        Assert.False(CrunchMath.MovesAwayFrom(start, new Vec3d(-1, 0, 0), center));
        Assert.Equal(0.0, CrunchMath.SweepEntry(start, new Vec3d(-1e9, 0, 0), center, 1e6));
    }
    [Fact]
    public void An_open_ended_crunch_starts_at_rest_and_cruises_after_the_ramp()
    {
        Assert.Equal(0.0, CrunchMath.RampUpSpeedFactor(0.0, 7.5), 9);
        Assert.Equal(0.5, CrunchMath.RampUpSpeedFactor(3.75, 7.5), 9);
        Assert.Equal(1.0, CrunchMath.RampUpSpeedFactor(7.5, 7.5), 9);
        Assert.Equal(1.0, CrunchMath.RampUpSpeedFactor(1000.0, 7.5), 9);
    }
    [Fact]
    public void An_open_ended_crunch_never_slows_down_or_stops_on_its_own()
    {
        double previous = 0.0;
        for (int i = 0; i <= 2000; i++)
        {
            double f = CrunchMath.RampUpSpeedFactor(i * 0.01, 7.5);
            Assert.True(f >= previous - 1e-12);
            previous = f;
        }
        Assert.Equal(1.0, previous, 9);
    }
    [Fact]
    public void An_open_ended_crunch_with_no_ramp_cruises_at_once()
        => Assert.Equal(1.0, CrunchMath.RampUpSpeedFactor(0.0, 0.0), 9);
    [Fact]
    public void The_ramp_up_covers_half_the_distance_of_cruising_through_it()
    {
        double d = CrunchMath.RampUpDisplacementPerTick(10.0, 0.0, 7.5, 7.5);
        Assert.Equal(0.5 * 7.5 * 10.0 * CrunchMath.C, d, 3);
    }
    [Fact]
    public void After_the_ramp_an_open_ended_crunch_covers_its_cruise_speed_every_second()
        => Assert.Equal(10.0 * CrunchMath.C, CrunchMath.RampUpDisplacementPerTick(10.0, 100.0, 1.0, 7.5), 3);
    [Fact]
    public void Open_ended_ticks_add_up_to_the_whole_distance()
    {
        const double ramp = 7.5, dt = 0.02, cruise = 25.0;
        double total = 0.0, t = 0.0;
        while (t < 60.0 - 1e-9) { total += CrunchMath.RampUpDisplacementPerTick(cruise, t, dt, ramp); t += dt; }
        double expected = cruise * CrunchMath.C * (60.0 - 0.5 * ramp);
        Assert.InRange(total / expected, 0.999999, 1.000001);
    }
    [Fact]
    public void An_open_ended_tick_matches_the_speed_factor()
    {
        double t = 2.0, dt = 0.001;
        double perTick = CrunchMath.RampUpDisplacementPerTick(1.0, t, dt, 7.5);
        double expected = CrunchMath.C * dt * CrunchMath.RampUpSpeedFactor(t + dt / 2, 7.5);
        Assert.InRange(perTick / expected, 0.999, 1.001);
    }
    [Fact]
    public void A_set_speed_needs_the_spool_that_buys_it()
    {
        Assert.Equal(5.0, CrunchMath.SpoolSecondsForCoefficient(0.25, 0.25, 250.0, 5.0, 1800.0), 9);
        Assert.Equal(1800.0, CrunchMath.SpoolSecondsForCoefficient(250.0, 0.25, 250.0, 5.0, 1800.0), 9);
        Assert.Equal(902.5, CrunchMath.SpoolSecondsForCoefficient(0.5 * (0.25 + 250.0), 0.25, 250.0, 5.0, 1800.0), 6);
    }
    [Fact]
    public void A_set_speed_outside_the_drives_range_needs_the_shortest_or_the_full_spool()
    {
        Assert.Equal(5.0, CrunchMath.SpoolSecondsForCoefficient(0.01, 0.25, 250.0, 5.0, 1800.0), 9);
        Assert.Equal(1800.0, CrunchMath.SpoolSecondsForCoefficient(900.0, 0.25, 250.0, 5.0, 1800.0), 9);
    }
    [Theory]
    [InlineData(0.25)]
    [InlineData(1.0)]
    [InlineData(25.0)]
    [InlineData(43.0)]
    [InlineData(200.0)]
    [InlineData(250.0)]
    public void The_spool_for_a_speed_buys_exactly_that_speed(double c)
    {
        double seconds = CrunchMath.SpoolSecondsForCoefficient(c, 0.25, 250.0, 5.0, 1800.0);
        Assert.Equal(c, CrunchMath.SpoolCoefficient(seconds, 0.25, 250.0, 5.0, 1800.0), 9);
    }
    [Fact]
    public void A_drive_with_no_room_to_rise_needs_the_full_spool_for_anything_above_its_minimum()
    {
        Assert.Equal(5.0, CrunchMath.SpoolSecondsForCoefficient(2.5, 2.5, 2.5, 5.0, 5.0), 9);
        Assert.Equal(5.0, CrunchMath.SpoolSecondsForCoefficient(3.0, 2.5, 2.5, 5.0, 5.0), 9);
    }
    [Fact]
    public void A_leg_that_is_not_capped_takes_its_distance_over_its_speed()
        => Assert.Equal(CrunchMath.SecondsForDistance(1e12, 10.0), CrunchMath.SecondsToCover(10.0, 250.0, 7.5, 1e12, 0.1), 6);
    [Fact]
    public void A_leg_whose_speed_would_pass_the_peak_cap_is_flown_slower_and_takes_longer()
    {
        double meters = 2.5e10;
        double seconds = CrunchMath.SecondsToCover(250.0, 250.0, 7.5, meters, 0.1);
        Assert.Equal(CrunchMath.SecondsForDistance(meters, 125.0), seconds, 6);
    }
    [Fact]
    public void Nothing_to_cover_takes_no_time()
    {
        Assert.Equal(0.0, CrunchMath.SecondsToCover(10.0, 250.0, 7.5, 0.0, 0.1), 9);
        Assert.Equal(0.0, CrunchMath.SecondsToCover(10.0, 250.0, 7.5, -5.0, 0.1), 9);
    }
    [Fact]
    public void Halfway_takes_half_as_long_as_the_whole_way_when_neither_is_capped()
        => Assert.Equal(0.5, CrunchMath.SecondsToCover(10.0, 250.0, 7.5, 5e12, 0.1) / CrunchMath.SecondsToCover(10.0, 250.0, 7.5, 1e13, 0.1), 9);
    [Fact]
    public void The_first_stretch_is_the_distance_covered_while_ramping_up()
        => Assert.Equal(2.5 * CrunchMath.C * 0.5 * 10.0, CrunchMath.FirstStretchMeters(2.5, 10.0, 1000.0), 3);
    [Fact]
    public void The_first_stretch_is_never_shorter_than_the_minimum()
    {
        Assert.Equal(1000.0, CrunchMath.FirstStretchMeters(0.0, 10.0, 1000.0), 9);
        Assert.Equal(1000.0, CrunchMath.FirstStretchMeters(2.5, 0.0, 1000.0), 9);
    }
    [Fact]
    public void A_sphere_the_first_stretch_clips_is_found_by_the_sweep()
    {
        var centre = new Vec3d(0.0, 0.0, 100.0);
        double stretch = CrunchMath.FirstStretchMeters(2.5, 10.0, 1000.0);
        var hit = CrunchMath.SweepEntry(new Vec3d(0.0, 0.0, 0.0), new Vec3d(0.0, 0.0, stretch), centre, 50.0);
        Assert.True(hit.HasValue);
    }
    [Fact]
    public void The_fastest_full_charge_is_its_cost_over_the_highest_draw()
        => Assert.Equal(180.0, CrunchMath.MinChargeSeconds(1800.0 * 5000.0, 50000.0), 9);
    [Fact]
    public void A_drive_with_no_draw_range_has_no_minimum_time_to_report()
    {
        Assert.Equal(0.0, CrunchMath.MinChargeSeconds(9e6, 0.0), 9);
        Assert.Equal(0.0, CrunchMath.MinChargeSeconds(-5.0, 50000.0), 9);
    }
    [Fact]
    public void Kerbin_escape_speed_at_its_dropout_edge_is_about_2_km_per_second()
        => Assert.InRange(CrunchMath.EscapeSpeed(3.5316e12, 1.68e6), 2040.0, 2060.0);
    [Fact]
    public void Capture_assistance_limits_fast_arrivals_to_a_fraction_of_escape_speed()
    {
        double escape = CrunchMath.EscapeSpeed(3.5316e12, 1.68e6);
        Assert.Equal(0.9 * escape, CrunchMath.CappedArrivalSpeed(20000.0, 3.5316e12, 1.68e6, 0.9), 6);
    }
    [Fact]
    public void Capture_assistance_leaves_slow_arrivals_alone()
        => Assert.Equal(500.0, CrunchMath.CappedArrivalSpeed(500.0, 3.5316e12, 1.68e6, 0.9), 9);
    const double Mu = 3.5316e12;
    const double R = 1.68e6;
    [Fact]
    public void Circular_orbit_has_its_periapsis_at_the_current_radius()
    {
        double v = Math.Sqrt(Mu / R);
        Assert.InRange(CrunchMath.PeriapsisRadius(Mu, R, v, R * v) / R, 1.0 - 1e-6, 1.0 + 1e-6);
    }
    [Fact]
    public void Sideways_and_faster_than_circular_puts_periapsis_at_the_current_radius()
    {
        double v = 1.2 * Math.Sqrt(Mu / R);
        Assert.Equal(R, CrunchMath.PeriapsisRadius(Mu, R, v, R * v), 3);
    }
    [Fact]
    public void Sideways_and_slower_than_circular_puts_periapsis_below_the_current_radius()
    {
        double v = 0.8 * Math.Sqrt(Mu / R);
        double nu = v * v * R / Mu;
        Assert.Equal(R * nu / (2.0 - nu), CrunchMath.PeriapsisRadius(Mu, R, v, R * v), 3);
    }
    [Fact]
    public void A_dead_radial_plunge_has_a_periapsis_at_the_center()
        => Assert.Equal(0.0, CrunchMath.PeriapsisRadius(Mu, R, 5000.0, 0.0), 6);
    [Fact]
    public void Min_speed_for_periapsis_gives_exactly_that_periapsis()
    {
        double rp = 0.5 * R;
        double v = CrunchMath.MinSpeedForPeriapsis(Mu, R, rp);
        Assert.InRange(v, 1.0, Math.Sqrt(Mu / R));
        Assert.Equal(rp, CrunchMath.PeriapsisRadius(Mu, R, v, R * v), 3);
    }
    [Fact]
    public void Min_speed_for_a_periapsis_at_or_above_the_radius_is_zero()
    {
        Assert.Equal(0.0, CrunchMath.MinSpeedForPeriapsis(Mu, R, R), 9);
        Assert.Equal(0.0, CrunchMath.MinSpeedForPeriapsis(Mu, R, 2.0 * R), 9);
    }
    [Fact]
    public void Moho_dropout_zone_sits_above_the_surface()
        => Assert.Equal(350000.0, CrunchMath.DropoutRadius(9646663.0, 250000.0, 0.0, 0.02, 100000.0, 3.0), 3);
    [Fact]
    public void Laythe_dropout_zone_clears_the_atmosphere()
        => Assert.Equal(650000.0, CrunchMath.DropoutRadius(3723645.0, 500000.0, 50000.0, 0.02, 100000.0, 3.0), 3);
    [Fact]
    public void Large_soi_uses_the_soi_fraction()
        => Assert.InRange(CrunchMath.DropoutRadius(84159286.0, 600000.0, 70000.0, 0.02, 100000.0, 3.0), 1.68e6, 1.69e6);
    [Fact]
    public void Dropout_zone_never_exceeds_the_soi()
        => Assert.Equal(50000.0, CrunchMath.DropoutRadius(50000.0, 10000.0, 0.0, 0.02, 100000.0, 3.0), 3);
    [Fact]
    public void Root_body_uses_a_multiple_of_its_radius()
        => Assert.Equal(3.0 * 261600000.0, CrunchMath.DropoutRadius(double.PositiveInfinity, 261600000.0, 0.0, 0.02, 100000.0, 3.0), 3);
    [Fact]
    public void Turn_rate_limit_follows_the_square_root_law_far_from_the_target()
        => Assert.Equal(Math.Sqrt(2.0 * 0.5 * 0.2 * 3.0), CrunchMath.TurnRateLimit(0.2, 3.0, 0.5, 10.0, 100.0), 9);
    [Fact]
    public void Turn_rate_limit_is_linear_close_to_the_target()
        => Assert.Equal(0.01, CrunchMath.TurnRateLimit(0.2, 0.01, 0.5, 10.0, 1.0), 9);
    [Fact]
    public void Turn_rate_limit_never_exceeds_the_maximum_rate()
        => Assert.Equal(0.3, CrunchMath.TurnRateLimit(50.0, 3.0, 0.5, 0.3, 100.0), 9);
    [Fact]
    public void Turn_rate_limit_is_zero_with_no_error_or_no_authority()
    {
        Assert.Equal(0.0, CrunchMath.TurnRateLimit(0.2, 0.0, 0.5, 1.0, 1.0), 9);
        Assert.Equal(0.0, CrunchMath.TurnRateLimit(0.0, 1.0, 0.5, 1.0, 1.0), 9);
    }
    [Fact]
    public void Intercept_speed_is_the_approach_speed_when_far()
        => Assert.Equal(200.0, CrunchMath.InterceptSpeed(75000.0, 200.0, 30.0), 9);
    [Fact]
    public void Intercept_speed_slows_down_when_close()
        => Assert.Equal(10.0, CrunchMath.InterceptSpeed(300.0, 200.0, 30.0), 9);
    [Fact]
    public void The_tube_never_drops_below_its_minimum_brightness_while_the_field_is_up()
    {
        Assert.Equal(0.125, CrunchMath.TubeBrightness(0.0, 1.0, 0.125), 9);
        Assert.Equal(0.125, CrunchMath.TubeBrightness(double.NaN, 1.0, 0.125), 9);
        Assert.Equal(0.125, CrunchMath.TubeBrightness(-2.0, 1.0, 0.125), 9);
    }
    [Fact]
    public void The_tube_still_reaches_full_brightness_at_the_given_speed()
    {
        Assert.Equal(1.0, CrunchMath.TubeBrightness(1.0, 1.0, 0.125), 9);
        Assert.Equal(1.0, CrunchMath.TubeBrightness(250.0, 1.0, 0.125), 9);
    }
    [Fact]
    public void The_tube_brightens_in_a_straight_line_from_its_minimum_to_full()
    {
        Assert.Equal(0.5625, CrunchMath.TubeBrightness(0.5, 1.0, 0.125), 9);
        Assert.Equal(0.25, CrunchMath.TubeBrightness(0.25, 1.0, 0.0), 9);
    }
    [Fact]
    public void A_zero_minimum_brightness_is_the_plain_speed_intensity()
    {
        for (int i = 0; i <= 40; i++)
            Assert.Equal(CrunchMath.SpeedIntensity(i * 0.05, 1.0), CrunchMath.TubeBrightness(i * 0.05, 1.0, 0.0), 9);
    }
    [Fact]
    public void A_minimum_brightness_outside_0_to_1_is_kept_in_range()
    {
        Assert.Equal(1.0, CrunchMath.TubeBrightness(0.0, 1.0, 3.0), 9);
        Assert.Equal(0.0, CrunchMath.TubeBrightness(0.0, 1.0, -1.0), 9);
    }
    [Fact]
    public void A_brighter_minimum_is_never_dimmer_at_any_speed()
    {
        for (int i = 0; i <= 40; i++)
            Assert.True(CrunchMath.TubeBrightness(i * 0.05, 1.0, 0.2) >= CrunchMath.TubeBrightness(i * 0.05, 1.0, 0.1) - 1e-12);
    }
    [Theory]
    [InlineData(5.0, "5")]
    [InlineData(0.25, "0.25")]
    [InlineData(0.004, "0")]
    [InlineData(999.0, "999")]
    [InlineData(12345.678, "12345.68")]
    public void Plain_numbers_have_no_separators(double value, string expected)
        => Assert.Equal(expected, CrunchMath.FormatNumber(value));
    [Theory]
    [InlineData(800.0, "800 m/s")]
    [InlineData(1000.0, "1 km/s")]
    [InlineData(12340.0, "12.34 km/s")]
    [InlineData(74948114.5, "74.95 Mm/s")]
    [InlineData(999.999, "1 km/s")]
    [InlineData(0.5, "0.5 m/s")]
    [InlineData(-2500.0, "-2.5 km/s")]
    public void Large_values_switch_to_bigger_units(double value, string expected)
        => Assert.Equal(expected, CrunchMath.FormatScaled(value, "m/s"));
    [Theory]
    [InlineData(8000.0, "8000 EC/s")]
    [InlineData(999999.0, "999999 EC/s")]
    [InlineData(1500000.0, "1.5 MEC/s")]
    [InlineData(2.5e9, "2.5 GEC/s")]
    public void Charge_scales_only_from_a_million(double value, string expected)
        => Assert.Equal(expected, CrunchMath.FormatScaled(value, "EC/s", 1e6));
    [Fact]
    public void Scaling_stops_at_tera()
        => Assert.Equal("5000 TEC", CrunchMath.FormatScaled(5e15, "EC"));
    [Fact]
    public void Adjusted_radius_is_unchanged_with_a_multiplier_of_one_and_no_player_altitude()
    {
        double natural = CrunchMath.DropoutRadius(84159286.0, 600000.0, 70000.0, 0.00625, 100000.0, 2.0);
        Assert.Equal(natural, CrunchMath.AdjustedDropoutRadius(natural, 600000.0, 70000.0, 84159286.0, 1.0, 0.0, 1000.0), 3);
    }
    [Fact]
    public void Multiplier_scales_the_altitude_not_the_radius()
        => Assert.Equal(600000.0 + 2.0 * 170000.0, CrunchMath.AdjustedDropoutRadius(770000.0, 600000.0, 70000.0, 84159286.0, 2.0, 0.0, 1000.0), 3);
    [Fact]
    public void Small_multiplier_stops_above_the_atmosphere()
        => Assert.Equal(600000.0 + 70000.0 + 1000.0, CrunchMath.AdjustedDropoutRadius(770000.0, 600000.0, 70000.0, 84159286.0, 0.1, 0.0, 1000.0), 3);
    [Fact]
    public void Player_altitude_is_added_to_the_sphere_altitude()
    {
        Assert.Equal(600000.0 + 170000.0 + 500000.0, CrunchMath.AdjustedDropoutRadius(770000.0, 600000.0, 70000.0, 84159286.0, 1.0, 500000.0, 1000.0), 3);
        Assert.Equal(600000.0 + 170000.0 + 50000.0, CrunchMath.AdjustedDropoutRadius(770000.0, 600000.0, 70000.0, 84159286.0, 1.0, 50000.0, 1000.0), 3);
    }
    [Fact]
    public void The_multiplier_scales_only_the_sphere_altitude_not_the_player_altitude()
        => Assert.Equal(600000.0 + 2.0 * 170000.0 + 10000.0, CrunchMath.AdjustedDropoutRadius(770000.0, 600000.0, 70000.0, 84159286.0, 2.0, 10000.0, 1000.0), 3);
    [Fact]
    public void A_negative_player_altitude_adds_nothing()
        => Assert.Equal(770000.0, CrunchMath.AdjustedDropoutRadius(770000.0, 600000.0, 70000.0, 84159286.0, 1.0, -50000.0, 1000.0), 3);
    [Fact]
    public void A_small_sum_of_sphere_and_player_altitude_still_stops_above_the_atmosphere()
        => Assert.Equal(600000.0 + 70000.0 + 1000.0, CrunchMath.AdjustedDropoutRadius(770000.0, 600000.0, 70000.0, 84159286.0, 0.1, 10000.0, 1000.0), 3);
    [Fact]
    public void Adjusted_radius_never_passes_the_soi()
        => Assert.Equal(84159286.0, CrunchMath.AdjustedDropoutRadius(770000.0, 600000.0, 70000.0, 84159286.0, 1.0, 1e9, 1000.0), 3);
    [Fact]
    public void Tiny_soi_keeps_its_own_radius()
        => Assert.Equal(50000.0, CrunchMath.AdjustedDropoutRadius(50000.0, 10000.0, 0.0, 50000.0, 1.0, 0.0, 1000.0), 3);
    [Fact]
    public void Root_body_has_no_soi_cap()
        => Assert.Equal(3.0 * 261600000.0 + 1e9, CrunchMath.AdjustedDropoutRadius(3.0 * 261600000.0, 261600000.0, 0.0, double.PositiveInfinity, 1.0, 1e9, 1000.0), 3);
    [Fact]
    public void Slider_max_is_a_multiple_of_the_own_altitude()
        => Assert.Equal(3400000.0, CrunchMath.DropoutAltitudeMax(170000.0, 84159286.0, 600000.0, 20.0), 3);
    [Fact]
    public void Slider_max_stops_at_the_soi()
        => Assert.Equal(2400000.0 - 200000.0, CrunchMath.DropoutAltitudeMax(100000.0, 2400000.0, 200000.0, 100.0), 3);
    [Fact]
    public void Slider_max_is_never_below_the_own_altitude()
        => Assert.Equal(40000.0, CrunchMath.DropoutAltitudeMax(40000.0, 50000.0, 30000.0, 20.0), 3);
    [Fact]
    public void Slider_max_has_no_soi_cap_for_a_star()
        => Assert.Equal(20.0 * 261600000.0, CrunchMath.DropoutAltitudeMax(261600000.0, double.PositiveInfinity, 261600000.0, 20.0), 3);
    [Fact]
    public void The_hazard_radius_is_where_gravity_equals_the_limit()
    {
        double radius = CrunchMath.HazardRadius(3.5316e12, 20.0);
        Assert.Equal(20.0, CrunchMath.GravityAt(3.5316e12, radius), 6);
    }
    [Fact]
    public void A_stronger_limit_pushes_the_hazard_radius_out()
        => Assert.True(CrunchMath.HazardRadius(3.5316e12, 5.0) > CrunchMath.HazardRadius(3.5316e12, 20.0));
    [Fact]
    public void A_heavier_body_has_a_bigger_hazard_radius()
        => Assert.True(CrunchMath.HazardRadius(1e18, 20.0) > CrunchMath.HazardRadius(1e12, 20.0));
    [Fact]
    public void No_limit_or_no_usable_mass_means_no_hazard_radius()
    {
        Assert.Equal(0.0, CrunchMath.HazardRadius(3.5316e12, 0.0), 9);
        Assert.Equal(0.0, CrunchMath.HazardRadius(3.5316e12, -1.0), 9);
        Assert.Equal(0.0, CrunchMath.HazardRadius(3.5316e12, double.NaN), 9);
        Assert.Equal(0.0, CrunchMath.HazardRadius(0.0, 20.0), 9);
        Assert.Equal(0.0, CrunchMath.HazardRadius(-5.0, 20.0), 9);
        Assert.Equal(0.0, CrunchMath.HazardRadius(double.NaN, 20.0), 9);
        Assert.Equal(0.0, CrunchMath.HazardRadius(double.PositiveInfinity, 20.0), 9);
    }
    [Fact]
    public void Gravity_follows_the_inverse_square_of_the_radius()
    {
        Assert.InRange(CrunchMath.GravityAt(3.5316e12, 600000.0), 9.80, 9.82);
        Assert.Equal(CrunchMath.GravityAt(3.5316e12, 600000.0) / 4.0, CrunchMath.GravityAt(3.5316e12, 1200000.0), 9);
    }
    [Fact]
    public void Gravity_at_no_radius_is_zero_rather_than_infinite()
    {
        Assert.Equal(0.0, CrunchMath.GravityAt(3.5316e12, 0.0), 9);
        Assert.Equal(0.0, CrunchMath.GravityAt(3.5316e12, -10.0), 9);
    }
    [Fact]
    public void The_zone_floor_is_the_largest_of_its_parts()
    {
        Assert.Equal(2e6, CrunchMath.ZoneFloorRadius(1e6, 1e5, 4.0, 2e6), 3);
        Assert.Equal(1e6, CrunchMath.ZoneFloorRadius(1e6, 1e5, 4.0, 0.0), 3);
        Assert.Equal(4e5, CrunchMath.ZoneFloorRadius(1e5, 1e5, 4.0, 0.0), 3);
        Assert.Equal(1e5, CrunchMath.ZoneFloorRadius(1e5, 1e5, 0.0, 0.0), 3);
    }
    [Fact]
    public void Unset_or_negative_zone_floor_parts_add_nothing()
    {
        Assert.Equal(0.0, CrunchMath.ZoneFloorRadius(0.0, 1e5, 0.0, 0.0), 9);
        Assert.Equal(0.0, CrunchMath.ZoneFloorRadius(0.0, 1e5, -3.0, -5.0), 9);
    }
    [Fact]
    public void No_safety_radius_gives_the_same_zone_as_before()
    {
        double without = CrunchMath.AdjustedDropoutRadius(770000.0, 600000.0, 70000.0, 84159286.0, 2.0, 10000.0, 1000.0);
        double with = CrunchMath.AdjustedDropoutRadius(770000.0, 600000.0, 70000.0, 84159286.0, 2.0, 10000.0, 1000.0, 0.0);
        Assert.Equal(without, with, 3);
        Assert.Equal(600000.0 + 2.0 * 170000.0 + 10000.0, with, 3);
    }
    [Fact]
    public void A_safety_radius_above_the_natural_zone_raises_it()
        => Assert.Equal(2e8, CrunchMath.AdjustedDropoutRadius(670000.0, 335000.0, 0.0, double.PositiveInfinity, 1.0, 0.0, 1000.0, 2e8), 3);
    [Fact]
    public void A_safety_radius_below_the_natural_zone_changes_nothing()
        => Assert.Equal(770000.0, CrunchMath.AdjustedDropoutRadius(770000.0, 600000.0, 70000.0, 84159286.0, 1.0, 0.0, 1000.0, 100000.0), 3);
    [Fact]
    public void A_small_multiplier_cannot_shrink_a_zone_below_its_safety_radius()
        => Assert.Equal(2e8, CrunchMath.AdjustedDropoutRadius(670000.0, 335000.0, 0.0, double.PositiveInfinity, 0.1, 0.0, 1000.0, 2e8), 3);
    [Fact]
    public void A_zero_multiplier_cannot_shrink_a_zone_below_its_safety_radius()
        => Assert.Equal(2e8, CrunchMath.AdjustedDropoutRadius(670000.0, 335000.0, 0.0, double.PositiveInfinity, 0.0, 0.0, 1000.0, 2e8), 3);
    [Fact]
    public void Player_altitude_is_added_on_top_of_the_safety_radius()
        => Assert.Equal(2e8 + 5e6, CrunchMath.AdjustedDropoutRadius(670000.0, 335000.0, 0.0, double.PositiveInfinity, 1.0, 5e6, 1000.0, 2e8), 3);
    [Fact]
    public void A_safety_radius_is_still_capped_by_a_finite_soi()
        => Assert.Equal(1e7, CrunchMath.AdjustedDropoutRadius(770000.0, 600000.0, 70000.0, 1e7, 1.0, 0.0, 1000.0, 2e8), 3);
    [Fact]
    public void A_star_has_no_soi_cap_on_its_safety_radius()
        => Assert.Equal(1e12, CrunchMath.AdjustedDropoutRadius(2.0 * 261600000.0, 261600000.0, 0.0, double.PositiveInfinity, 1.0, 0.0, 1000.0, 1e12), 3);
    [Theory]
    [InlineData(1.1723328e18, 261600000.0, 0.0, double.PositiveInfinity)]
    [InlineData(1.6860938e11, 250000.0, 0.0, 9646663.0)]
    [InlineData(8.1717302e12, 700000.0, 90000.0, 85109365.0)]
    [InlineData(3.5316e12, 600000.0, 70000.0, 84159286.0)]
    [InlineData(2.82528e14, 6000000.0, 200000.0, 2455985200.0)]
    [InlineData(7.4410815e10, 210000.0, 0.0, 119080000.0)]
    [InlineData(2.82528e12, 600000.0, 0.0, 10856518.0)]
    [InlineData(1.962e12, 500000.0, 50000.0, 3723645.8)]
    public void A_20_m_per_s2_limit_leaves_every_stock_zone_and_capture_orbit_alone(double mu, double radius, double atmosphere, double soi)
    {
        double natural = CrunchMath.DropoutRadius(soi, radius, atmosphere, 0.00625, 100000.0, 2.0);
        double hazard = CrunchMath.HazardRadius(mu, 20.0);
        double floor = CrunchMath.ZoneFloorRadius(hazard, radius, 0.0, 0.0);
        double before = CrunchMath.AdjustedDropoutRadius(natural, radius, atmosphere, soi, 1.0, 0.0, 1000.0);
        double after = CrunchMath.AdjustedDropoutRadius(natural, radius, atmosphere, soi, 1.0, 0.0, 1000.0, floor);
        Assert.Equal(before, after, 3);
        Assert.True(hazard <= radius + atmosphere + 50000.0);
    }
    [Fact]
    public void A_star_zone_of_two_radii_is_deadly_around_a_neutron_star_and_the_limit_fixes_it()
    {
        const double mu = 7.46e17;
        const double radius = 335150.0;
        double natural = CrunchMath.DropoutRadius(double.PositiveInfinity, radius, 0.0, 0.00625, 100000.0, 2.0);
        double before = CrunchMath.AdjustedDropoutRadius(natural, radius, 0.0, double.PositiveInfinity, 1.0, 0.0, 1000.0);
        double floor = CrunchMath.ZoneFloorRadius(CrunchMath.HazardRadius(mu, 20.0), radius, 0.0, 0.0);
        double after = CrunchMath.AdjustedDropoutRadius(natural, radius, 0.0, double.PositiveInfinity, 1.0, 0.0, 1000.0, floor);
        Assert.Equal(2.0 * radius, before, 3);
        Assert.True(CrunchMath.GravityAt(mu, before) > 1e6);
        Assert.True(2.0 * mu * 77.6 / (before * before * before) > 100.0);
        Assert.True(after > 100.0 * before);
        Assert.InRange(CrunchMath.GravityAt(mu, after), 19.99, 20.01);
        Assert.True(2.0 * mu * 77.6 / (after * after * after) < 1e-3);
    }
    [Fact]
    public void A_radius_multiplier_enlarges_a_star_zone_and_the_gravity_limit_still_applies()
    {
        double floor = CrunchMath.ZoneFloorRadius(CrunchMath.HazardRadius(1e12, 20.0), 335150.0, 4.0, 0.0);
        Assert.Equal(4.0 * 335150.0, floor, 3);
        double heavy = CrunchMath.ZoneFloorRadius(CrunchMath.HazardRadius(7.46e17, 20.0), 335150.0, 4.0, 0.0);
        Assert.Equal(CrunchMath.HazardRadius(7.46e17, 20.0), heavy, 3);
    }
    [Fact]
    public void The_ring_limit_is_the_ring_radius_with_the_fx_padding()
        => Assert.Equal(3.75 * 1.125, CrunchMath.RingLimit(3.75, 1.125, 0.5), 9);
    [Fact]
    public void A_tiny_ring_still_has_the_minimum_limit()
        => Assert.Equal(0.5, CrunchMath.RingLimit(0.1, 1.125, 0.5), 9);
    [Fact]
    public void A_part_inside_the_limit_is_not_oversize()
    {
        Assert.False(CrunchMath.ExceedsRing(3.0, 4.2));
        Assert.False(CrunchMath.ExceedsRing(4.2, 4.2));
    }
    [Fact]
    public void A_part_past_the_limit_is_oversize()
        => Assert.True(CrunchMath.ExceedsRing(4.21, 4.2));
    [Fact]
    public void Nothing_is_oversize_without_a_limit()
    {
        Assert.False(CrunchMath.ExceedsRing(100.0, 0.0));
        Assert.False(CrunchMath.ExceedsRing(100.0, -1.0));
    }
    [Fact]
    public void A_wider_ring_never_makes_more_parts_oversize()
    {
        for (int i = 0; i <= 40; i++)
        {
            bool narrow = CrunchMath.ExceedsRing(4.0, CrunchMath.RingLimit(1.0 + i * 0.1, 1.125, 0.5));
            bool wide = CrunchMath.ExceedsRing(4.0, CrunchMath.RingLimit(1.0 + (i + 1) * 0.1, 1.125, 0.5));
            Assert.True(!wide || narrow);
        }
    }
    [Fact]
    public void Dense_air_is_above_the_density_limit_and_thin_air_is_not()
    {
        Assert.True(CrunchMath.IsDenseAtmosphere(1.225, 0.05));
        Assert.False(CrunchMath.IsDenseAtmosphere(0.01, 0.05));
        Assert.False(CrunchMath.IsDenseAtmosphere(0.05, 0.05));
    }
    [Fact]
    public void Vacuum_is_never_dense_and_no_limit_means_no_detonation()
    {
        Assert.False(CrunchMath.IsDenseAtmosphere(0.0, 0.05));
        Assert.False(CrunchMath.IsDenseAtmosphere(50.0, 0.0));
    }
    [Fact]
    public void Spool_heat_is_a_clamped_fraction_of_the_energy_drawn()
    {
        Assert.Equal(250.0, CrunchMath.SpoolHeat(1000.0, 0.25), 6);
        Assert.Equal(0.0, CrunchMath.SpoolHeat(-5.0, 0.25), 6);
        Assert.Equal(1000.0, CrunchMath.SpoolHeat(1000.0, 4.0), 6);
        Assert.Equal(0.0, CrunchMath.SpoolHeat(1000.0, -1.0), 6);
    }
    [Fact]
    public void Stored_energy_is_what_remains_after_heat_and_never_negative()
    {
        Assert.Equal(750.0, CrunchMath.StoredEnergy(1000.0, 250.0), 6);
        Assert.Equal(0.0, CrunchMath.StoredEnergy(100.0, 250.0), 6);
    }
    [Fact]
    public void Discharge_duration_scales_with_stored_energy()
    {
        Assert.Equal(10.0, CrunchMath.DischargeSeconds(200000.0, 20000.0), 6);
        Assert.True(CrunchMath.DischargeSeconds(400000.0, 20000.0) > CrunchMath.DischargeSeconds(200000.0, 20000.0));
        Assert.Equal(0.0, CrunchMath.DischargeSeconds(1000.0, 0.0), 6);
    }
    [Fact]
    public void Discharge_steps_never_exceed_what_is_left()
    {
        Assert.Equal(500.0, CrunchMath.DischargeStep(10000.0, 1000.0, 0.5), 6);
        Assert.Equal(30.0, CrunchMath.DischargeStep(30.0, 1000.0, 0.5), 6);
        Assert.Equal(0.0, CrunchMath.DischargeStep(-1.0, 1000.0, 0.5), 6);
    }
    [Fact]
    public void Spool_and_discharge_heat_together_equal_the_energy_drawn()
    {
        double drawn = 987654.0, heat = CrunchMath.SpoolHeat(drawn, 0.25);
        double left = CrunchMath.StoredEnergy(drawn, heat), dumped = 0.0;
        while (left > 0.0)
        {
            double step = CrunchMath.DischargeStep(left, 20000.0, 0.02);
            dumped += step;
            left -= step;
        }
        Assert.Equal(drawn, heat + dumped, 3);
    }
    [Fact]
    public void Temperature_fraction_is_relative_to_the_limit()
    {
        Assert.Equal(0.5, CrunchMath.TemperatureFraction(1000.0, 2000.0), 6);
        Assert.Equal(0.0, CrunchMath.TemperatureFraction(1000.0, 0.0), 6);
        Assert.Equal(0.0, CrunchMath.TemperatureFraction(-5.0, 2000.0), 6);
    }
    [Fact]
    public void Heat_hold_latches_until_the_release_fraction()
    {
        Assert.False(CrunchMath.HeatHold(false, 0.89, 0.9, 0.75));
        Assert.True(CrunchMath.HeatHold(false, 0.9, 0.9, 0.75));
        Assert.True(CrunchMath.HeatHold(true, 0.8, 0.9, 0.75));
        Assert.False(CrunchMath.HeatHold(true, 0.75, 0.9, 0.75));
        Assert.False(CrunchMath.HeatHold(false, 0.8, 0.9, 0.75));
    }
}