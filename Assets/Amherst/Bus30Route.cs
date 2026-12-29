namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Copper Loop. Directed runs on routes.bin, from and through inclusive.
        // Follow every intermediate sample with the ordinary traffic lane solver.
        static readonly (int road,int from,int through)[] Bus30Ways = {
            (2651,0,3), // North Pleasant Street
            (2667,0,3), // North Pleasant Street
            (2668,0,12), // North Pleasant Street
            (5028,0,3), // North Pleasant Street
            (4747,10,0), // North Pleasant Street
            (2281,0,14), // North Pleasant Street
            (2118,29,0), // North Pleasant Street
            (4995,0,4), // North Pleasant Street
            (2251,0,6), // North Pleasant Street
            (653,0,10), // North Pleasant Street
            (2482,16,0), // North Pleasant Street
            (2025,39,0), // North Pleasant Street
            (4988,1,0), // North Pleasant Street
            (2483,6,0), // North Pleasant Street
            (2028,0,6), // North Pleasant Street
            (2530,0,1), // connector
            (2010,0,4), // connector
            (2500,0,1), // connector
            (2027,0,4), // North Pleasant Street
            (2340,35,0), // North Pleasant Street
            (854,41,0), // North Pleasant Street
            (2554,8,0), // North Pleasant Street
            (2553,18,0), // North Pleasant Street
            (4855,3,0), // North Pleasant Street
            (5134,1,0), // North Pleasant Street
            (1841,0,7), // Sunderland Road
            (2249,0,6), // Montague Road
            (2248,0,1), // Montague Road
            (2524,0,7), // Montague Road
            (2523,2,0), // Montague Road
            (678,0,16), // Cowls Road
            (3462,13,0), // Sunderland Road
            (3463,1,0), // Sunderland Road
            (2521,7,0), // Sunderland Road
            (462,0,8), // Sunderland Road
            (5134,0,1), // North Pleasant Street
            (4855,0,3), // North Pleasant Street
            (2553,0,18), // North Pleasant Street
            (2554,0,8), // North Pleasant Street
            (854,0,41), // North Pleasant Street
            (2340,0,35), // North Pleasant Street
            (2029,0,1), // North Pleasant Street
            (2892,0,4), // North Pleasant Street
            (2503,0,1), // connector
            (2024,0,4), // Governors Drive
            (699,0,24), // Governors Drive
            (3856,0,11), // Governors Drive
            (199,0,28), // Governors Drive
            (86,0,7), // Commonwealth Avenue
            (2647,8,0), // Commonwealth Avenue
            (5067,1,0), // Commonwealth Avenue
            (5063,0,5), // Commonwealth Avenue
            (5066,1,0), // Commonwealth Avenue
            (5061,1,0), // Commonwealth Avenue
            (3483,2,0), // Commonwealth Avenue
            (5190,14,0), // Commonwealth Avenue
            (728,1,0), // Commonwealth Avenue
            (5035,0,3), // Commonwealth Avenue
            (2517,0,7), // Massachusetts Avenue
            (5033,0,3), // Massachusetts Avenue
            (5034,0,1), // Massachusetts Avenue
            (4832,0,1), // University Drive
            (2035,0,2), // University Drive
            (4839,3,0), // University Drive
            (2515,7,0), // University Drive
            (4049,5,0), // University Drive
            (4840,1,0), // University Drive
            (4054,0,3), // University Drive
            (5024,0,1), // University Drive
            (5025,0,5), // University Drive
            (5026,0,2), // University Drive
            (4051,0,3), // University Drive
            (4841,1,0), // University Drive
            (4880,1,0), // University Drive
            (2036,2,0), // University Drive
            (2512,3,0), // University Drive
            (4905,2,0), // University Drive
            (5424,0,2), // University Drive
            (5427,9,19), // connector
            (5423,0,5), // University Drive
            (2540,7,0), // University Drive
            (4990,3,0), // University Drive
            (4881,0,3), // University Drive
            (4991,6,0), // University Drive
            (533,0,6), // University Drive
            (2591,0,3), // University Drive
            (558,4,7), // Northampton Road
            (2536,0,2), // Northampton Road
            (5017,0,1), // Northampton Road
            (2590,0,5), // Northampton Road
            (241,0,4), // Russell Street
            (870,0,1), // Russell Street
            (1842,0,10), // Russell Street
            (1952,0,2), // Russell Street
            (5198,0,1), // Russell Street
            (5197,0,4), // Russell Street
            (3481,0,2), // Russell Street
            (117,0,12), // Russell Street
            (2594,0,2), // Russell Street
            (2574,0,1), // Russell Street
            (1877,3,0), // Russell Street
            (2237,7,0), // Russell Street
            (5238,3,0), // Russell Street
            (2238,3,0), // Russell Street
            (2898,20,0), // Russell Street
            (1812,3,0), // Russell Street
            (59,55,53), // Russell Street
            (207,0,18), // Mill Valley Road
            (4976,12,0), // South Maple Street
            (2582,1,0), // South Maple Street
            (222,0,1), // South Maple Street
            (5479,0,1), // South Maple Street
            (5142,0,3), // South Maple Street
            (2495,0,3), // South Maple Street
            (1839,0,1), // Russell Street
            (3482,0,16), // Russell Street
            (1843,0,1), // Russell Street
            (3480,0,4), // Russell Street
            (2534,0,10), // Russell Street
            (869,0,2), // Northampton Road
            (198,0,1), // Northampton Road
            (557,0,7), // Northampton Road
            (2592,0,4), // Northampton Road
            (1838,0,1), // Northampton Road
            (4058,0,29), // Northampton Road
            (5239,0,1), // Northampton Road
            (903,0,13), // Lincoln Avenue
            (4879,3,25), // Amity Street
            (923,0,4), // North Pleasant Street
            (2666,0,1), // North Pleasant Street
            (2665,0,2), // North Pleasant Street
            (2650,0,4), // North Pleasant Street
        };
    }
}
