import React from 'react';
import AboutHero from './Aboutcomponents/AboutHero' 
import Mission from './Aboutcomponents/Mission';
import ValueProp from './Aboutcomponents/ValueProp';

const AboutPage = () => {
  return (
    <div className="flex flex-col w-full">
      <AboutHero />
      <Mission />
      <ValueProp />
    </div>
  );
};

export default AboutPage;